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

public class OpportunityServices : IOpportunityServices
{
    private readonly IOpportunityRepository _repository;
    private readonly IMapper _mapper;
    private readonly ILeadRepository _leadRepository;
    private readonly IClientRepository _clientRepository;
    public OpportunityServices(
        IOpportunityRepository repository 
        , ILeadRepository leadRepository,
        IClientRepository  clientRepository
        , IMapper mapper)
    {
        _repository = repository;
        _leadRepository = leadRepository;
        _clientRepository = clientRepository;
        _mapper = mapper;
    }
    public async Task<PaginatedList<OpportunityDto>> GetAllAsync(GetOpportunitiesQueryDto queryDto, CancellationToken cancellationToken = default)
    {
        var predicate = BuildPredicate(queryDto);

        var opportunites =
            await _repository.GetPaginatedWithServiceInterestsAsync
            (queryDto.PageNumber, queryDto.PageSize
                , predicate, items
                    => ApplySorting(items, queryDto.SortBy, queryDto.Descending),
                cancellationToken);
        
        var result = _mapper.Map<IReadOnlyList<OpportunityDto>>(opportunites.Items);
        
        return new PaginatedList<OpportunityDto>
        (
            result, opportunites.TotalCount, opportunites.PageNumber,
            opportunites.PageSize
            );
    }

    public async Task<GenericResult<OpportunityDto>> CreateAsync(CreateOpportunityDto dto, CancellationToken cancellationToken = default)
    {
        if (dto.ServiceInterestIds is null ||
            dto.ServiceInterestIds.Count == 0)
        {
            return GenericResult<OpportunityDto>.Failure(
                OpportunityErrors.ServiceInterestRequired);
        }

        var lead = await _leadRepository.GetByIdAsync(
            dto.LeadId,
            cancellationToken);

        if (lead is null)
        {
            return GenericResult<OpportunityDto>.Failure(
                OpportunityErrors.LeadNotFound);
        }

        if (lead.Status != LeadStatus.Qualified)
        {
            return GenericResult<OpportunityDto>.Failure(
                OpportunityErrors.LeadNotQualified);
        }

        var services = await _repository.GetServicesByIdsAsync(
            dto.ServiceInterestIds,
            cancellationToken);

        if (services.Count != dto.ServiceInterestIds.Count)
        {
            return GenericResult<OpportunityDto>.Failure(
                OpportunityErrors.ServiceNotFound);
        }

        var opportunity = _mapper.Map<Opportunity>(dto);
        opportunity.Stage = OpportunityStage.Open;
        opportunity.ServiceInterests = services.ToList();

        await _repository.AddAsync(opportunity, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        return GenericResult<OpportunityDto>.Success(
            _mapper.Map<OpportunityDto>(opportunity));
    }

    public async Task<GenericResult<OpportunityDto>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var opportunity = await _repository.GetOpportunityByIdAsync(id, cancellationToken);
        
        if (opportunity is null)
            return GenericResult<OpportunityDto>.Failure(OpportunityErrors.NotFound);
        
        var result = _mapper.Map<OpportunityDto>(opportunity);
        
        return GenericResult<OpportunityDto>.Success(result);
    }

    public async Task<GenericResult<OpportunityDto>> UpdateAsync(Guid id, UpdateOpportunityDto dto, CancellationToken cancellationToken = default)
    {
        var opportunity =
            await _repository.GetOpportunityByIdForUpdateAsync(id, cancellationToken);

        if (opportunity is null)
            return GenericResult<OpportunityDto>.Failure(OpportunityErrors.NotFound);

        if (string.IsNullOrWhiteSpace(dto.Version))
            return GenericResult<OpportunityDto>.Failure(OpportunityErrors.InvalidVersion);

        byte[] requestedVersion;

        try
        {
            requestedVersion = Convert.FromBase64String(dto.Version);
        }
        catch (FormatException)
        {
            return GenericResult<OpportunityDto>.Failure(OpportunityErrors.InvalidVersion);
        }

        if (!opportunity.RowVersion.SequenceEqual(requestedVersion))
        {
            return GenericResult<OpportunityDto>.Failure(
                OpportunityErrors.VersionConflict);
        }

        if (opportunity.Stage is OpportunityStage.Won or OpportunityStage.Lost)
        {
            return GenericResult<OpportunityDto>.Failure(
                OpportunityErrors.InvalidTransition);
        }

        var services = await _repository.GetServicesByIdsAsync(
            dto.ServiceInterestIds,
            cancellationToken);

        if (services.Count != dto.ServiceInterestIds.Count)
        {
            return GenericResult<OpportunityDto>.Failure(OpportunityErrors.ServiceNotFound);
        }

        _mapper.Map(dto, opportunity);
        opportunity.ServiceInterests.Clear();

        foreach (var service in services)
            opportunity.ServiceInterests.Add(service);

        _repository.SetOriginalRowVersion(opportunity, requestedVersion);

        try
        {
            await _repository.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            return GenericResult<OpportunityDto>.Failure(OpportunityErrors.VersionConflict);
        }

        var result = _mapper.Map<OpportunityDto>(opportunity);
        return GenericResult<OpportunityDto>.Success(result);
    }

    public async Task<GenericResult<OpportunityDto>> MoveStageAsync(Guid id,
        MoveOpportunityStageDto dto,
        CancellationToken cancellationToken = default)
    {
        var opportunity = await _repository.GetOpportunityByIdForUpdateAsync(id, cancellationToken);
        
        if (opportunity is null)
            return GenericResult<OpportunityDto>.Failure(OpportunityErrors.NotFound);
        
        if (dto.Stage is not OpportunityStage.Proposal and not OpportunityStage.Negotiation)
        {
            return GenericResult<OpportunityDto>.Failure(
                OpportunityErrors.InvalidStage);
        }          
  
        if (string.IsNullOrWhiteSpace(dto.Version))
            return GenericResult<OpportunityDto>.Failure(OpportunityErrors.InvalidVersion);
        
        byte[] requestedVersion;
        try
        {
            requestedVersion = Convert.FromBase64String(dto.Version);
        }
        catch (FormatException)
        {
            return GenericResult<OpportunityDto>.Failure(OpportunityErrors.InvalidVersion);    
        }
        if (!opportunity.RowVersion.SequenceEqual(requestedVersion))
            return GenericResult<OpportunityDto>.Failure(OpportunityErrors.VersionConflict);

        var isForwardMove = dto.Stage.Value switch
        {
            OpportunityStage.Proposal => opportunity.Stage == OpportunityStage.Open, OpportunityStage.Negotiation
                => opportunity.Stage is OpportunityStage.Open
                    or OpportunityStage.Proposal, 
            _ => false
        };
        if (!isForwardMove)
            return GenericResult<OpportunityDto>.Failure(OpportunityErrors.InvalidTransition);
        
        opportunity.Stage = dto.Stage.Value;
        _repository.SetOriginalRowVersion(opportunity, requestedVersion);
        try
        {
            await _repository.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            return GenericResult<OpportunityDto>.Failure(OpportunityErrors.VersionConflict);    
        }
        var result = _mapper.Map<OpportunityDto>(opportunity);
        return GenericResult<OpportunityDto>.Success(result);
        
    }

    public async Task<GenericResult<OpportunityDto>> MarkWonAsync(Guid id, string? version, CancellationToken cancellationToken = default)
    {
        var opportunity = await _repository.GetOpportunityByIdForUpdateAsync(id, cancellationToken);
        if (opportunity is null)
            return GenericResult<OpportunityDto>.Failure(OpportunityErrors.NotFound);
        if (string.IsNullOrWhiteSpace(version))
            return GenericResult<OpportunityDto>.Failure(OpportunityErrors.InvalidVersion);
        byte[] requestedVersion;
        try
        {
            requestedVersion = Convert.FromBase64String(version);
        }
        catch (FormatException)
        {
            return GenericResult<OpportunityDto>.Failure(OpportunityErrors.InvalidVersion);    
        }
        if (!opportunity.RowVersion.SequenceEqual(requestedVersion))
            return GenericResult<OpportunityDto>.Failure(OpportunityErrors.VersionConflict);
        
        var isStageOpen = opportunity.Stage is OpportunityStage.Negotiation 
            or OpportunityStage.Proposal or OpportunityStage.Open;
        
        if (!isStageOpen)
            return GenericResult<OpportunityDto>.Failure(OpportunityErrors.InvalidTransition);

        if (opportunity.ExpectedValue is null || opportunity.ExpectedValue < 0
                                              || opportunity.ServiceInterests.Count == 0)
        {
            return GenericResult<OpportunityDto>.Failure(OpportunityErrors.WonRequirementsNotMet);    
        }
        
        opportunity.Stage = OpportunityStage.Won;
        _repository.SetOriginalRowVersion(opportunity, requestedVersion);
        try
        {
            await _repository.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            return GenericResult<OpportunityDto>.Failure(OpportunityErrors.VersionConflict);    
        }
        var result = _mapper.Map<OpportunityDto>(opportunity);
        return GenericResult<OpportunityDto>.Success(result);
    }

    public async Task<GenericResult<OpportunityDto>> MarkLostAsync(
        Guid id,
        string? reason,
        string? version,
        CancellationToken cancellationToken = default)
    {
        var opportunity =
            await _repository.GetOpportunityByIdForUpdateAsync(
                id,
                cancellationToken);

        if (opportunity is null)
            return GenericResult<OpportunityDto>.Failure(OpportunityErrors.NotFound);

        var normalizedReason = reason?.Trim();

        if (string.IsNullOrWhiteSpace(normalizedReason))
            return GenericResult<OpportunityDto>.Failure("LOST_REASON_REQUIRED");

        if (string.IsNullOrWhiteSpace(version))
            return GenericResult<OpportunityDto>.Failure(OpportunityErrors.InvalidVersion);

        byte[] requestedVersion;

        try
        {
            requestedVersion = Convert.FromBase64String(version);
        }
        catch (FormatException)
        {
            return GenericResult<OpportunityDto>.Failure(OpportunityErrors.InvalidVersion);
        }

        if (!opportunity.RowVersion.SequenceEqual(requestedVersion))
        {
            return GenericResult<OpportunityDto>.Failure(
                OpportunityErrors.VersionConflict);
        }

        var isOpenStage = opportunity.Stage is
            OpportunityStage.Open or
            OpportunityStage.Proposal or
            OpportunityStage.Negotiation;

        if (!isOpenStage)
        {
            return GenericResult<OpportunityDto>.Failure(
                OpportunityErrors.InvalidTransition);
        }

        opportunity.Stage = OpportunityStage.Lost;
        opportunity.LostReason = normalizedReason;

        _repository.SetOriginalRowVersion(opportunity, requestedVersion);

        try
        {
            await _repository.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            return GenericResult<OpportunityDto>.Failure(
                OpportunityErrors.VersionConflict);
        }

        return GenericResult<OpportunityDto>.Success(
            _mapper.Map<OpportunityDto>(opportunity));
    }

    public async Task<GenericResult<IReadOnlyList<ClientMatchDto>>> GetClientMatchesAsync(Guid opportunityId, CancellationToken cancellationToken = default)
    {
        var opportunity = await _repository.GetOpportunityWithLeadAsync(opportunityId,
            cancellationToken);

        if (opportunity is null)
        {
            return GenericResult<IReadOnlyList<ClientMatchDto>>.Failure(OpportunityErrors.NotFound);
        }

        var lead = opportunity.Lead;

        if (lead is null)
        {
            return GenericResult<IReadOnlyList<ClientMatchDto>>.Success([]);
        }

        var matches = await FindClientMatchesAsync(
            lead.CompanyName,
            lead.Email,
            lead.PhoneNumber,
            cancellationToken);

        return GenericResult<IReadOnlyList<ClientMatchDto>>.Success(matches);
    }

    public async Task<GenericResult<ConversionResultDto>> ConvertToClientAsync(
        Guid opportunityId,
        ConvertOpportunityDto request,
        CancellationToken cancellationToken = default)
    {
        if (request.LinkToExistingClientId.HasValue == (request.Client is not null))
        {
            return GenericResult<ConversionResultDto>.Failure(
                OpportunityErrors.InvalidConversionRequest);
        }

        var opportunity =
            await _repository.GetOpportunityByIdForUpdateAsync(
                opportunityId,
                cancellationToken);

        if (opportunity is null)
        {
            return GenericResult<ConversionResultDto>.Failure(
                OpportunityErrors.NotFound);
        }

        if (opportunity.ClientId.HasValue)
        {
            return GenericResult<ConversionResultDto>.Failure(
                OpportunityErrors.AlreadyConverted);
        }

        if (opportunity.Stage != OpportunityStage.Won)
        {
            return GenericResult<ConversionResultDto>.Failure(
                OpportunityErrors.InvalidTransition);
        }

        if (string.IsNullOrWhiteSpace(request.Version))
        {
            return GenericResult<ConversionResultDto>.Failure(
                OpportunityErrors.InvalidVersion);
        }

        byte[] requestedVersion;

        try
        {
            requestedVersion = Convert.FromBase64String(request.Version);
        }
        catch (FormatException)
        {
            return GenericResult<ConversionResultDto>.Failure(
                OpportunityErrors.InvalidVersion);
        }

        if (!opportunity.RowVersion.SequenceEqual(requestedVersion))
        {
            return GenericResult<ConversionResultDto>.Failure(
                OpportunityErrors.VersionConflict);
        }

        Client client;
        var clientCreated = false;

        if (request.LinkToExistingClientId.HasValue)
        {
            var existingClient =
                await _clientRepository.GetByIdForUpdateAsync(
                    request.LinkToExistingClientId.Value,
                    cancellationToken);

            if (existingClient is null)
            {
                return GenericResult<ConversionResultDto>.Failure(
                    OpportunityErrors.ClientNotFound);
            }

            client = existingClient;
        }
        else
        {
            var clientRequest = request.Client;
            if (clientRequest is null || string.IsNullOrWhiteSpace(clientRequest.Name))
            {
                return GenericResult<ConversionResultDto>.Failure(
                    OpportunityErrors.InvalidConversionRequest);
            }

            var duplicates = await FindClientMatchesAsync(
                clientRequest.Name,
                clientRequest.Email,
                clientRequest.Phone,
                cancellationToken);

            if (duplicates.Count > 0)
            {
                return GenericResult<ConversionResultDto>.Failure(
                    OpportunityErrors.DuplicateClient);
            }

            client = new Client
            {
                Name = clientRequest.Name.Trim(),
                Email = string.IsNullOrWhiteSpace(clientRequest.Email)
                    ? null
                    : clientRequest.Email.Trim(),
                PhoneNumber = string.IsNullOrWhiteSpace(clientRequest.Phone)
                    ? null
                    : clientRequest.Phone.Trim(),
                // The API's identifier currently maps to the domain TaxNumber.
                TaxNumber = string.IsNullOrWhiteSpace(clientRequest.Identifier)
                    ? null
                    : clientRequest.Identifier.Trim(),
                OriginOpportunityId = opportunity.Id,
                IsActive = true
            };

            await _clientRepository.AddAsync(client, cancellationToken);
            clientCreated = true;
        }

        opportunity.ClientId = client.Id;
        _repository.SetOriginalRowVersion(opportunity, requestedVersion);

        try
        {
            await _repository.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            return GenericResult<ConversionResultDto>.Failure(
                OpportunityErrors.VersionConflict);
        }

        return GenericResult<ConversionResultDto>.Success(
            new ConversionResultDto
            {
                ClientId = client.Id,
                OpportunityId = opportunity.Id,
                ClientCreated = clientCreated
            });
    }

    private async Task<IReadOnlyList<ClientMatchDto>> FindClientMatchesAsync(
        string? companyName,
        string? email,
        string? phone,
        CancellationToken cancellationToken)
    {
        var normalizedCompanyName = NormalizeText(companyName);
        var normalizedEmail = NormalizeText(email);
        var normalizedPhone = NormalizePhone(phone);
        var clients = await _clientRepository.GetAllAsync(
            cancellationToken: cancellationToken);

        var matches = new List<ClientMatchDto>();

        foreach (var client in clients)
        {
            var matchedOn = new List<string>();

            if (normalizedCompanyName is not null &&
                (NormalizeText(client.Name) == normalizedCompanyName ||
                 NormalizeText(client.LegalName) == normalizedCompanyName))
            {
                matchedOn.Add("companyName");
            }

            if (normalizedEmail is not null &&
                NormalizeText(client.Email) == normalizedEmail)
            {
                matchedOn.Add("email");
            }

            if (normalizedPhone is not null &&
                NormalizePhone(client.PhoneNumber) == normalizedPhone)
            {
                matchedOn.Add("phone");
            }

            if (matchedOn.Count > 0)
            {
                matches.Add(new ClientMatchDto
                {
                    ClientId = client.Id,
                    Name = client.Name,
                    MatchedOn = matchedOn
                });
            }
        }

        return matches;
    }

    private static Expression<Func<Opportunity, bool>> BuildPredicate(
        GetOpportunitiesQueryDto query)
    {
        var search = query.Search?.Trim();

        return opportunity =>
            (!query.Stage.HasValue ||
                opportunity.Stage == query.Stage.Value) &&
            (!query.LeadId.HasValue ||
                opportunity.LeadId == query.LeadId.Value) &&
            (!query.OwnerId.HasValue ||
                opportunity.OwnerId == query.OwnerId.Value) &&
            (!query.ServiceId.HasValue ||
                opportunity.ServiceInterests.Any(
                    service => service.Id == query.ServiceId.Value)) &&
            (!query.MinValue.HasValue ||
                (opportunity.ExpectedValue.HasValue &&
                 opportunity.ExpectedValue.Value >= query.MinValue.Value)) &&
            (!query.MaxValue.HasValue ||
                (opportunity.ExpectedValue.HasValue &&
                 opportunity.ExpectedValue.Value <= query.MaxValue.Value)) &&
            (!query.CreatedFrom.HasValue ||
                opportunity.CreatedAt >= query.CreatedFrom.Value) &&
            (!query.CreatedTo.HasValue ||
                opportunity.CreatedAt <= query.CreatedTo.Value) &&
            (!query.IsConverted.HasValue ||
                (query.IsConverted.Value
                    ? opportunity.ClientId.HasValue
                    : !opportunity.ClientId.HasValue)) &&
            (string.IsNullOrEmpty(search) ||
                opportunity.Name.Contains(search));
    }

    private static IOrderedQueryable<Opportunity> ApplySorting(
        IQueryable<Opportunity> opportunities,
        string? sortBy,
        bool descending)
    {
        return (sortBy?.Trim().ToLowerInvariant(), descending) switch
        {
            ("name", false) =>
                opportunities
                    .OrderBy(opportunity => opportunity.Name)
                    .ThenBy(opportunity => opportunity.Id),

            ("name", true) =>
                opportunities
                    .OrderByDescending(opportunity => opportunity.Name)
                    .ThenByDescending(opportunity => opportunity.Id),

            ("expectedvalue", false) =>
                opportunities
                    .OrderBy(opportunity => opportunity.ExpectedValue)
                    .ThenBy(opportunity => opportunity.Id),

            ("expectedvalue", true) =>
                opportunities
                    .OrderByDescending(opportunity => opportunity.ExpectedValue)
                    .ThenByDescending(opportunity => opportunity.Id),

            ("stage", false) =>
                opportunities
                    .OrderBy(opportunity => opportunity.Stage)
                    .ThenBy(opportunity => opportunity.Id),

            ("stage", true) =>
                opportunities
                    .OrderByDescending(opportunity => opportunity.Stage)
                    .ThenByDescending(opportunity => opportunity.Id),

            ("createdat", false) =>
                opportunities
                    .OrderBy(opportunity => opportunity.CreatedAt)
                    .ThenBy(opportunity => opportunity.Id),

            _ =>
                opportunities
                    .OrderByDescending(opportunity => opportunity.CreatedAt)
                    .ThenByDescending(opportunity => opportunity.Id)
        };
    }
    private static string? NormalizeText(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim().ToUpperInvariant();
    }

    private static string? NormalizePhone(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var digits = new string(value.Where(char.IsDigit).ToArray());
        return digits.Length == 0 ? null : digits;
    }
}
