using System.Linq.Expressions;
using System.Text.Json;
using AutoMapper;
using ERP.Application.Common.Errors;
using ERP.Application.Common.Exceptions;
using ERP.Application.Common.Models;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.Services;
using ERP.Application.Repositories.CRM;
using ERP.Application.Repositories.Audit;
using ERP.Application.Repositories.Services;
using ERP.Application.Services.Interfaces.Services;
using ERP.Domain.Entities.Services;
using ERP.Domain.Entities.Audit;
using ERP.Domain.Enums;

namespace ERP.Application.Services.Implementations.Services;

public sealed class ContractServices : IContractServices
{
    private readonly IContractRepository _repository;
    private readonly IClientRepository _clientRepository;
    private readonly IServiceRepository _serviceRepository;
    private readonly IAuditLogRepository _auditLogRepository;
    private readonly IMapper _mapper;

    public ContractServices(
        IContractRepository repository,
        IClientRepository clientRepository,
        IServiceRepository serviceRepository,
        IAuditLogRepository auditLogRepository,
        IMapper mapper)
    {
        _repository = repository;
        _clientRepository = clientRepository;
        _serviceRepository = serviceRepository;
        _auditLogRepository = auditLogRepository;
        _mapper = mapper;
    }

    public async Task<PaginatedList<ContractDto>> GetAllAsync(
        GetContractsQueryDto query,
        CancellationToken cancellationToken = default)
    {
        var contracts = await _repository.GetPaginatedAsync(
            query.PageNumber,
            query.PageSize,
            BuildPredicate(query),
            items => ApplySorting(items, query.SortBy, query.Descending),
            cancellationToken);

        return new PaginatedList<ContractDto>(
            _mapper.Map<IReadOnlyList<ContractDto>>(contracts.Items),
            contracts.TotalCount,
            contracts.PageNumber,
            contracts.PageSize);
    }

    public async Task<GenericResult<ContractDto>> CreateAsync(
        CreateContractDto dto,
        CancellationToken cancellationToken = default)
    {
        var validationError = ValidateDetails(
            dto.Title, dto.StartDate, dto.EndDate, dto.Value);
        if (validationError is not null)
            return Failure(validationError);
        if (dto.ClientId == Guid.Empty)
            return Failure(ContractErrors.ClientNotFound);

        var client = await _clientRepository.GetByIdAsync(dto.ClientId, cancellationToken);
        if (client is null)
            return Failure(ContractErrors.ClientNotFound);
        if (!client.IsActive)
            return Failure(ContractErrors.ClientInactive);

        var requestedServices = dto.Services ?? [];
        if (requestedServices.Any(item => item.Price.HasValue && item.Price.Value < 0))
            return Failure(ContractErrors.InvalidContractedServicePrice);

        var serviceIds = requestedServices.Select(item => item.ServiceId).ToArray();
        if (serviceIds.Any(id => id == Guid.Empty) ||
            serviceIds.Distinct().Count() != serviceIds.Length)
            return Failure(ContractErrors.DuplicateContractService);

        IReadOnlyList<Service> activeServices = serviceIds.Length == 0
            ? []
            : await _serviceRepository.GetAllAsync(
                service => serviceIds.Contains(service.Id) && service.IsActive,
                cancellationToken: cancellationToken);

        if (activeServices.Count != serviceIds.Length)
        {
            IReadOnlyList<Service> foundServices = serviceIds.Length == 0
                ? []
                : await _serviceRepository.GetAllAsync(
                    service => serviceIds.Contains(service.Id),
                    cancellationToken: cancellationToken);

            return foundServices.Count == serviceIds.Length
                ? Failure(ContractErrors.ServiceInactive)
                : Failure(ContractErrors.ServiceNotFound);
        }

        var contract = _mapper.Map<Contract>(dto);
        contract.ContractNumber = GenerateContractNumber();
        contract.Status = ContractStatus.Draft;
        contract.Title = dto.Title.Trim();
        contract.Terms = NormalizeOptionalText(dto.Terms);
        contract.ContractServices = requestedServices.Select(item => new ContractService
        {
            ContractId = contract.Id,
            ServiceId = item.ServiceId,
            Description = NormalizeOptionalText(item.Description),
            AgreedPrice = item.Price,
            BillingBasis = NormalizeOptionalText(item.BillingBasis)
        }).ToList();

        await _repository.AddAsync(contract, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        var savedContract = await _repository.GetWithServicesAsync(
            contract.Id, cancellationToken);
        return savedContract is null
            ? Failure(ContractErrors.NotFound)
            : Success(savedContract);
    }

    public async Task<GenericResult<ContractDto>> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var contract = await _repository.GetWithServicesAsync(id, cancellationToken);
        return contract is null
            ? Failure(ContractErrors.NotFound)
            : Success(contract);
    }

    public async Task<GenericResult<ContractDto>> UpdateAsync(
        Guid id,
        UpdateContractDto dto,
        CancellationToken cancellationToken = default)
    {
        var contract = await _repository.GetByIdForUpdateAsync(id, cancellationToken);
        if (contract is null)
            return Failure(ContractErrors.NotFound);

        if (contract.Status is not ContractStatus.Draft and not ContractStatus.Active)
            return Failure(ContractErrors.InvalidTransition);

        var validationError = ValidateDetails(
            dto.Title, dto.StartDate, dto.EndDate, dto.Value);
        if (validationError is not null)
            return Failure(validationError);

        if (!TryDecodeVersion(dto.Version, out var requestedVersion))
            return Failure(ContractErrors.InvalidVersion);
        if (!contract.RowVersion.SequenceEqual(requestedVersion))
            return Failure(ContractErrors.VersionConflict);

        var oldValue = contract.ContractValue;
        var oldTerms = contract.Terms;
        var auditFinancialChanges = contract.Status == ContractStatus.Active &&
            (oldValue != dto.Value || oldTerms != NormalizeOptionalText(dto.Terms));

        _mapper.Map(dto, contract);
        contract.Title = dto.Title.Trim();
        contract.Terms = NormalizeOptionalText(dto.Terms);
        _repository.SetOriginalRowVersion(contract, requestedVersion);

        if (auditFinancialChanges)
        {
            var oldValues = JsonSerializer.Serialize(new
            {
                Value = oldValue,
                Terms = oldTerms
            });
            var newValues = JsonSerializer.Serialize(new
            {
                Value = contract.ContractValue,
                Terms = contract.Terms
            });

            await _auditLogRepository.AddAsync(new AuditLog
            {
                Action = "ContractFinancialTermsUpdated",
                EntityType = nameof(Contract),
                EntityId = contract.Id.ToString(),
                OldValues = oldValues,
                NewValues = newValues,
                OccurredAt = DateTime.UtcNow
            }, cancellationToken);
        }

        try
        {
            await _repository.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            return Failure(ContractErrors.VersionConflict);
        }

        var updatedContract = await _repository.GetWithServicesAsync(id, cancellationToken);
        return updatedContract is null
            ? Failure(ContractErrors.NotFound)
            : Success(updatedContract);
    }

    public Task<GenericResult<ContractDto>> ActivateAsync(
        Guid id,
        string? version,
        CancellationToken cancellationToken = default)
    {
        return TransitionAsync(
            id,
            version,
            async (contract, ct) =>
            {
                if (contract.Status != ContractStatus.Draft)
                    return ContractErrors.InvalidTransition;

                if (contract.ContractServices.Count == 0)
                    return ContractErrors.ServicesRequired;

                if (contract.StartDate == default ||
                    (contract.EndDate.HasValue &&
                     contract.StartDate > contract.EndDate.Value))
                {
                    return ContractErrors.InvalidDates;
                }

                var client = await _clientRepository.GetByIdAsync(
                    contract.ClientId,
                    ct);

                if (client is null)
                    return ContractErrors.ClientNotFound;

                if (!client.IsActive)
                    return ContractErrors.ClientInactive;

                return null;
            },
            contract => contract.Status = ContractStatus.Active,
            cancellationToken);
    }

    public Task<GenericResult<ContractDto>> SuspendAsync(
    Guid id,
    ChangeContractStatusDto request,
    CancellationToken cancellationToken = default) =>
    TransitionAsync(
        id,
        request.Version,
        (contract, _) => Task.FromResult<string?>(
            contract.Status == ContractStatus.Active
                ? null
                : ContractErrors.InvalidTransition),
        contract => contract.Status = ContractStatus.Suspended,
        cancellationToken,
        request.Reason);

public Task<GenericResult<ContractDto>> ResumeAsync(
    Guid id,
    ChangeContractStatusDto request,
    CancellationToken cancellationToken = default) =>
    TransitionAsync(
        id,
        request.Version,
        (contract, _) => Task.FromResult<string?>(
            contract.Status == ContractStatus.Suspended
                ? null
                : ContractErrors.InvalidTransition),
        contract => contract.Status = ContractStatus.Active,
        cancellationToken,
        request.Reason);

public Task<GenericResult<ContractDto>> CompleteAsync(
    Guid id,
    ChangeContractStatusDto request,
    CancellationToken cancellationToken = default) =>
    TransitionAsync(
        id,
        request.Version,
        (contract, _) => Task.FromResult<string?>(
            contract.Status == ContractStatus.Active
                ? null
                : ContractErrors.InvalidTransition),
        contract => contract.Status = ContractStatus.Completed,
        cancellationToken,
        request.Reason);

public Task<GenericResult<ContractDto>> TerminateAsync(
    Guid id,
    TerminateContractDto request,
    CancellationToken cancellationToken = default)
{
    var reason = request.Reason?.Trim();

    if (string.IsNullOrWhiteSpace(reason))
    {
        return Task.FromResult(
            Failure(ContractErrors.TerminationReasonRequired));
    }

    return TransitionAsync(
        id,
        request.Version,
        (contract, _) => Task.FromResult<string?>(
            contract.Status is ContractStatus.Draft or ContractStatus.Active
                ? null
                : ContractErrors.InvalidTransition),
        contract =>
        {
            contract.Status = ContractStatus.Terminated;
            contract.TerminationReason = reason;
        },
        cancellationToken,
        reason);
}

    public async Task<GenericResult<PaginatedList<ContractChangeDto>>> GetHistoryAsync(
        Guid id,
        GetContractHistoryQueryDto query,
        CancellationToken cancellationToken = default)
    {
        if (await _repository.GetByIdAsync(id, cancellationToken) is null)
            return GenericResult<PaginatedList<ContractChangeDto>>.Failure(ContractErrors.NotFound);

        if (query.From.HasValue && query.To.HasValue && query.From.Value > query.To.Value)
            return GenericResult<PaginatedList<ContractChangeDto>>.Failure(ContractErrors.InvalidHistoryRange);

        if (query.PageNumber < 1 || query.PageSize is < 1 or > GetContractHistoryQueryDto.MaximumPageSize)
            return GenericResult<PaginatedList<ContractChangeDto>>.Failure(ContractErrors.InvalidHistoryRange);

        var entityId = id.ToString();
        var entries = await _auditLogRepository.GetAllAsync(
            query.PageNumber,
            query.PageSize,
            log => log.EntityType == nameof(Contract) && log.EntityId == entityId &&
                   (!query.From.HasValue || log.OccurredAt >= query.From.Value) &&
                   (!query.To.HasValue || log.OccurredAt <= query.To.Value),
            logs => logs.OrderByDescending(log => log.OccurredAt).ThenByDescending(log => log.Id),
            cancellationToken);

        var page = new PaginatedList<ContractChangeDto>(
            entries.Items.Select(log => new ContractChangeDto
            {
                OccurredAt = log.OccurredAt,
                UserId = log.ActorId,
                Action = log.Action,
                OldValues = log.OldValues,
                NewValues = log.NewValues
            }).ToList(),
            entries.TotalCount,
            entries.PageNumber,
            entries.PageSize);

        return GenericResult<PaginatedList<ContractChangeDto>>.Success(page);
    }
    
    private async Task<GenericResult<ContractDto>> TransitionAsync(
        Guid id,
        string? version,
        Func<Contract, CancellationToken, Task<string?>> validate,
        Action<Contract> apply,
        CancellationToken cancellationToken
        , string? reason = null)
    {
        var contract = await _repository.GetWithServicesForUpdateAsync(
            id,
            cancellationToken);

        if (contract is null)
            return Failure(ContractErrors.NotFound);

        if (!TryDecodeVersion(version, out var requestedVersion))
            return Failure(ContractErrors.InvalidVersion);

        if (!contract.RowVersion.SequenceEqual(requestedVersion))
            return Failure(ContractErrors.VersionConflict);

        var validationError = await validate(contract, cancellationToken);
        if (validationError is not null)
            return Failure(validationError);

        var oldStatus = contract.Status;
        apply(contract);

        _repository.SetOriginalRowVersion(contract, requestedVersion);

        await _auditLogRepository.AddAsync(
            new AuditLog
            {
                Action = "ContractStatusChanged",
                EntityType = nameof(Contract),
                EntityId = contract.Id.ToString(),
                OldValues = JsonSerializer.Serialize(new { Status = oldStatus }),
                NewValues = JsonSerializer.Serialize(new { Status = contract.Status , Reason = NormalizeOptionalText(reason) }),
                OccurredAt = DateTime.UtcNow
            },
            cancellationToken);

        try
        {
            await _repository.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            return Failure(ContractErrors.VersionConflict);
        }

        var updatedContract = await _repository.GetWithServicesAsync(
            id,
            cancellationToken);

        return updatedContract is null
            ? Failure(ContractErrors.NotFound)
            : Success(updatedContract);
    }

    private static Expression<Func<Contract, bool>> BuildPredicate(
        GetContractsQueryDto query)
    {
        var search = string.IsNullOrWhiteSpace(query.Search)
            ? null
            : query.Search.Trim();

        return contract =>
            (!query.ClientId.HasValue || contract.ClientId == query.ClientId.Value) &&
            (!query.Status.HasValue || contract.Status == query.Status.Value) &&
            (!query.OwnerId.HasValue || contract.OwnerId == query.OwnerId.Value) &&
            (!query.StartFrom.HasValue || contract.StartDate >= query.StartFrom.Value) &&
            (!query.StartTo.HasValue || contract.StartDate <= query.StartTo.Value) &&
            (!query.EndFrom.HasValue ||
                (contract.EndDate.HasValue && contract.EndDate.Value >= query.EndFrom.Value)) &&
            (!query.EndTo.HasValue ||
                (contract.EndDate.HasValue && contract.EndDate.Value <= query.EndTo.Value)) &&
            (!query.ServiceId.HasValue || contract.ContractServices.Any(
                item => item.ServiceId == query.ServiceId.Value)) &&
            (search == null || contract.ContractNumber.Contains(search) ||
             contract.Title.Contains(search));
    }

    private static IOrderedQueryable<Contract> ApplySorting(
        IQueryable<Contract> contracts,
        string? sortBy,
        bool descending)
    {
        return (sortBy?.Trim().ToLowerInvariant(), descending) switch
        {
            ("contractnumber", false) => contracts.OrderBy(item => item.ContractNumber).ThenBy(item => item.Id),
            ("contractnumber", true) => contracts.OrderByDescending(item => item.ContractNumber).ThenByDescending(item => item.Id),
            ("startdate", false) => contracts.OrderBy(item => item.StartDate).ThenBy(item => item.Id),
            ("startdate", true) => contracts.OrderByDescending(item => item.StartDate).ThenByDescending(item => item.Id),
            ("enddate", false) => contracts.OrderBy(item => item.EndDate).ThenBy(item => item.Id),
            ("enddate", true) => contracts.OrderByDescending(item => item.EndDate).ThenByDescending(item => item.Id),
            ("value", false) => contracts.OrderBy(item => item.ContractValue).ThenBy(item => item.Id),
            ("value", true) => contracts.OrderByDescending(item => item.ContractValue).ThenByDescending(item => item.Id),
            ("createdat", false) => contracts.OrderBy(item => item.CreatedAt).ThenBy(item => item.Id),
            _ => contracts.OrderByDescending(item => item.CreatedAt).ThenByDescending(item => item.Id)
        };
    }

    private static string? ValidateDetails(
        string? title,
        DateOnly startDate,
        DateOnly? endDate,
        decimal? value)
    {
        if (string.IsNullOrWhiteSpace(title))
            return "CONTRACT_TITLE_REQUIRED";
        if (startDate == default || (endDate.HasValue && startDate > endDate.Value))
            return ContractErrors.InvalidDates;
        if (value.HasValue && value.Value < 0)
            return ContractErrors.InvalidValue;
        return null;
    }

    private static string GenerateContractNumber() =>
        $"CTR-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid():N}"[..24].ToUpperInvariant();

    private static string? NormalizeOptionalText(string? value) =>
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

    private GenericResult<ContractDto> Success(Contract contract) =>
        GenericResult<ContractDto>.Success(_mapper.Map<ContractDto>(contract));

    private static GenericResult<ContractDto> Failure(string error) =>
        GenericResult<ContractDto>.Failure(error);
}
