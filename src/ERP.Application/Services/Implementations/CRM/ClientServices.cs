using System.Linq.Expressions;
using AutoMapper;
using ERP.Application.Common.Errors;
using ERP.Application.Common.Exceptions;
using ERP.Application.Common.Models;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.CRM;
using ERP.Application.Repositories.CRM;
using ERP.Application.Services.Interfaces.CRM;
using ERP.Domain.Entities.CRM;
using ERP.Domain.Enums;

namespace ERP.Application.Services.Implementations.CRM;

public sealed class ClientServices : IClientServices
{
    private readonly IClientRepository _repository;
    private readonly IOpportunityRepository _opportunityRepository;
    private readonly IMapper _mapper;

    public ClientServices(
        IClientRepository repository,
        IOpportunityRepository opportunityRepository,
        IMapper mapper)
    {
        _repository = repository;
        _opportunityRepository = opportunityRepository;
        _mapper = mapper;
    }

    public async Task<PaginatedList<ClientDto>> GetAllAsync(
        GetClientsQueryDto query,
        CancellationToken cancellationToken = default)
    {
        var clients = await _repository.GetAllAsync(
            query.PageNumber,
            query.PageSize,
            BuildPredicate(query),
            items => ApplySorting(items, query.SortBy, query.Descending),
            cancellationToken);

        return new PaginatedList<ClientDto>(
            _mapper.Map<IReadOnlyList<ClientDto>>(clients.Items),
            clients.TotalCount,
            clients.PageNumber,
            clients.PageSize);
    }

    public async Task<GenericResult<ClientDto>> CreateAsync(
        CreateClientDto dto,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
            return Failure(ClientErrors.NameRequired);

        if (await HasDuplicateAsync(dto.Name, dto.Identifier, dto.Email, dto.Phone,
                excludedClientId: null, cancellationToken))
            return Failure(ClientErrors.Duplicate);

        Opportunity? originOpportunity = null;
        if (dto.OriginOpportunityId.HasValue)
        {
            originOpportunity = await _opportunityRepository.GetOpportunityByIdForUpdateAsync(
                dto.OriginOpportunityId.Value, cancellationToken);

            if (originOpportunity is null)
                return Failure(ClientErrors.OriginOpportunityNotFound);
            if (originOpportunity.Stage != OpportunityStage.Won)
                return Failure(ClientErrors.OriginOpportunityNotWon);
            if (originOpportunity.ClientId.HasValue)
                return Failure(ClientErrors.OriginOpportunityAlreadyConverted);
        }

        var client = _mapper.Map<Client>(dto);
        NormalizeClient(client);
        client.IsActive = true;

        if (originOpportunity is not null)
        {
            client.OriginOpportunityId = originOpportunity.Id;
            originOpportunity.ClientId = client.Id;
        }

        await _repository.AddAsync(client, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        return Success(client);
    }

    public async Task<GenericResult<ClientDto>> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var client = await _repository.GetByIdAsync(id, cancellationToken);
        if (client is null)
            return Failure(ClientErrors.NotFound);

        var counts = await _repository.GetRelatedCountsAsync(id, cancellationToken);
        var dto = _mapper.Map<ClientDto>(client);
        dto.ContractCount = counts.ContractCount;
        dto.InvoiceCount = counts.InvoiceCount;
        dto.OpportunityCount = counts.OpportunityCount;

        return GenericResult<ClientDto>.Success(dto);
    }

    public async Task<GenericResult<ClientDto>> UpdateAsync(
        Guid id,
        UpdateClientDto dto,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
            return Failure(ClientErrors.NameRequired);

        var client = await _repository.GetByIdForUpdateAsync(id, cancellationToken);
        if (client is null)
            return Failure(ClientErrors.NotFound);

        if (!TryDecodeVersion(dto.Version, out var requestedVersion))
            return Failure(ClientErrors.InvalidVersion);
        if (!client.RowVersion.SequenceEqual(requestedVersion))
            return Failure(ClientErrors.VersionConflict);

        if (await HasDuplicateAsync(dto.Name, dto.Identifier, dto.Email, dto.Phone,
                id, cancellationToken))
            return Failure(ClientErrors.Duplicate);

        _mapper.Map(dto, client);
        NormalizeClient(client);
        _repository.SetOriginalRowVersion(client, requestedVersion);

        try
        {
            await _repository.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            return Failure(ClientErrors.VersionConflict);
        }

        return Success(client);
    }

    public Task<GenericResult<ClientDto>> ActivateAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        SetActiveAsync(id, true, cancellationToken);

    public Task<GenericResult<ClientDto>> DeactivateAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        SetActiveAsync(id, false, cancellationToken);

    public async Task<GenericResult<bool>> DeleteAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var client = await _repository.GetByIdForUpdateAsync(id, cancellationToken);
        if (client is null)
            return GenericResult<bool>.Failure(ClientErrors.NotFound);

        if (await _repository.HasProtectedHistoryAsync(id, cancellationToken))
            return GenericResult<bool>.Failure(ClientErrors.HasHistory);

        client.IsDeleted = true;
        client.DeletedAt = DateTime.UtcNow;

        try
        {
            await _repository.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            return GenericResult<bool>.Failure(ClientErrors.VersionConflict);
        }

        return GenericResult<bool>.Success(true);
    }

    private async Task<GenericResult<ClientDto>> SetActiveAsync(
        Guid id,
        bool isActive,
        CancellationToken cancellationToken)
    {
        var client = await _repository.GetByIdForUpdateAsync(id, cancellationToken);
        if (client is null)
            return Failure(ClientErrors.NotFound);

        if (client.IsActive == isActive)
            return Success(client);

        client.IsActive = isActive;
        try
        {
            await _repository.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            return Failure(ClientErrors.VersionConflict);
        }

        return Success(client);
    }

    private async Task<bool> HasDuplicateAsync(
        string? name,
        string? identifier,
        string? email,
        string? phone,
        Guid? excludedClientId,
        CancellationToken cancellationToken)
    {
        var clients = await _repository.GetAllAsync(cancellationToken: cancellationToken);

        return clients.Any(client => client.Id != excludedClientId &&
            ClientIdentityMatcher.GetMatchedAttributes(
                client, name, email, phone, identifier).Count > 0);
    }

    private static Expression<Func<Client, bool>> BuildPredicate(GetClientsQueryDto query)
    {
        var search = string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim();
        var status = query.Status?.Trim().ToLowerInvariant();

        return client =>
            (!query.OwnerId.HasValue || client.OwnerId == query.OwnerId.Value) &&
            (status == null || (status == "active" && client.IsActive) ||
             (status == "inactive" && !client.IsActive)) &&
            (!query.CreatedFrom.HasValue || client.CreatedAt >= query.CreatedFrom.Value) &&
            (!query.CreatedTo.HasValue || client.CreatedAt <= query.CreatedTo.Value) &&
            (search == null || client.Name.Contains(search) ||
             (client.TaxNumber != null && client.TaxNumber.Contains(search)) ||
             (client.Email != null && client.Email.Contains(search)));
    }

    private static IOrderedQueryable<Client> ApplySorting(
        IQueryable<Client> clients,
        string? sortBy,
        bool descending) => (sortBy?.Trim().ToLowerInvariant(), descending) switch
    {
        ("name", false) => clients.OrderBy(client => client.Name).ThenBy(client => client.Id),
        ("name", true) => clients.OrderByDescending(client => client.Name).ThenByDescending(client => client.Id),
        ("createdat", false) => clients.OrderBy(client => client.CreatedAt).ThenBy(client => client.Id),
        _ => clients.OrderByDescending(client => client.CreatedAt).ThenByDescending(client => client.Id)
    };

    private static void NormalizeClient(Client client)
    {
        client.Name = client.Name.Trim();
        client.TaxNumber = NullIfBlank(client.TaxNumber);
        client.Email = NullIfBlank(client.Email);
        client.PhoneNumber = NullIfBlank(client.PhoneNumber);
        client.Address = NullIfBlank(client.Address);
        client.Industry = NullIfBlank(client.Industry);
    }

    private static string? NullIfBlank(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static bool TryDecodeVersion(string? version, out byte[] rowVersion)
    {
        rowVersion = [];
        if (string.IsNullOrWhiteSpace(version))
            return false;

        try
        {
            rowVersion = Convert.FromBase64String(version);
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private GenericResult<ClientDto> Success(Client client) =>
        GenericResult<ClientDto>.Success(_mapper.Map<ClientDto>(client));

    private static GenericResult<ClientDto> Failure(string error) =>
        GenericResult<ClientDto>.Failure(error);
}
