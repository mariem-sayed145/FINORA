using System.Linq.Expressions;
using AutoMapper;
using ERP.Application.Common.Exceptions;
using ERP.Application.Common.Errors;
using ERP.Application.Common.Models;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.CRM;
using ERP.Application.Repositories.CRM;
using ERP.Application.Services.Interfaces.CRM;
using ERP.Domain.Entities.CRM;
using ERP.Domain.Enums;

namespace ERP.Application.Services.Implementations.CRM;

public class LeadServices : ILeadServices
{
    private readonly ILeadRepository _repository;
    private readonly IMapper _mapper;

    public LeadServices(ILeadRepository repository , IMapper mapper)
    {
        _repository = repository;
        _mapper = mapper;
    }

    public async Task<IReadOnlyList<LeadDto>> GetAllAsync(
    GetLeadsQueryDto query,
    CancellationToken cancellationToken = default)
    {
        var predicate = BuildPredicate(query);

        var leads = await _repository.GetAllAsync(
            predicate,
            q => ApplySorting(q, query.SortBy, query.Descending),
            cancellationToken);

        return _mapper.Map<IReadOnlyList<LeadDto>>(leads);
    }

    public async Task<PaginatedList<LeadDto>> GetAllPaginatedAsync(
        GetLeadsQueryDto query,
        CancellationToken cancellationToken = default)
    {
        var predicate = BuildPredicate(query);

        var leads = await _repository.GetAllAsync(
            query.PageNumber,
            query.PageSize,
            predicate,
            q => ApplySorting(q, query.SortBy, query.Descending),
            cancellationToken);

        return new PaginatedList<LeadDto>(
            _mapper.Map<IReadOnlyList<LeadDto>>(leads.Items),
            leads.TotalCount,
            leads.PageNumber,
            leads.PageSize);
    }



    public async Task<GenericResult<LeadDto>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var lead = await _repository.GetByIdAsync(id, cancellationToken);

        if (lead is null)
            return GenericResult<LeadDto>.Failure(LeadErrors.NotFound);

        var result = _mapper.Map<LeadDto>(lead);
        
        return GenericResult<LeadDto>.Success(result);
    }
    

    public async Task<GenericResult<LeadDto>> CreateAsync(CreateLeadDto createLeadDto, CancellationToken cancellationToken = default)
    {
        if (!HasContactInfo(createLeadDto.Email, createLeadDto.PhoneNumber))
            return GenericResult<LeadDto>.Failure("At least an email address or phone number is required.");

        var lead = _mapper.Map<Lead>(createLeadDto);

        await _repository.AddAsync(lead, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        var result = _mapper.Map<LeadDto>(lead);
        
        return GenericResult<LeadDto>.Success(result);
    }

    

    public async Task<GenericResult<LeadDto>> UpdateAsync(Guid id, UpdateLeadDto updateLeadDto, CancellationToken cancellationToken = default)
    {
        if (!HasContactInfo(updateLeadDto.Email, updateLeadDto.PhoneNumber))
            return GenericResult<LeadDto>.Failure("At least an email address or phone number is required.");

        byte[] requestedVersion;

        try
        {
            requestedVersion = Convert.FromBase64String(updateLeadDto.Version);
        }
        catch (FormatException)
        {
            return GenericResult<LeadDto>.Failure("Invalid version.");
        }
        
        var lead = await _repository.GetByIdForUpdateAsync(id, cancellationToken);

        if (lead is null)
            return GenericResult<LeadDto>.Failure(LeadErrors.NotFound);

        if (lead.Status == LeadStatus.Unqualified)
            return GenericResult<LeadDto>.Failure(LeadErrors.Disqualified);
        
        if(!lead.RowVersion.SequenceEqual(requestedVersion))
            return GenericResult<LeadDto>.Failure(LeadErrors.VersionConflict);
        
        _mapper.Map(updateLeadDto, lead);
        _repository.SetOriginalRowVersion(lead, requestedVersion);

        try
        {
            await _repository.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            return GenericResult<LeadDto>.Failure(LeadErrors.VersionConflict);
        }

        var result = _mapper.Map<LeadDto>(lead);
        
        return GenericResult<LeadDto>.Success(result);
    }

    public Task<GenericResult<LeadDto>> MarkLeadContacted(
        Guid id, string? note, string? version, CancellationToken cancellationToken = default)
    {
        return TransitionAsync(
            id,
            version,
            lead => lead.Status == LeadStatus.New ? null : LeadErrors.InvalidTransition,
            lead =>
            {
                lead.Status = LeadStatus.Contacted;
                AppendNote(lead, note);
            },
            cancellationToken);
    }

    public Task<GenericResult<LeadDto>> QualifyLeadAsync(
        Guid id, string? note, string? version, CancellationToken cancellationToken = default)
    {
        return TransitionAsync(
            id,
            version,
            lead => lead.Status == LeadStatus.Contacted ? null : LeadErrors.InvalidTransition,
            lead =>
            {
                lead.Status = LeadStatus.Qualified;
                AppendNote(lead, note);
            },
            cancellationToken);
    }

    public Task<GenericResult<LeadDto>> DisqualifyLeadAsync(
        Guid id, string? reason, string? version, CancellationToken cancellationToken = default)
    {
        var normalizedReason = reason?.Trim();
        if (string.IsNullOrWhiteSpace(normalizedReason))
            return Task.FromResult(GenericResult<LeadDto>.Failure("DISQUALIFICATION_REASON_REQUIRED"));

        return TransitionAsync(
            id, version, lead => lead.Status is LeadStatus.New or LeadStatus.Contacted ? null
                : LeadErrors.InvalidTransition,
            lead =>
            {
                lead.Status = LeadStatus.Unqualified;
                AppendNote(lead, $"Disqualified: {normalizedReason}");
            },
            cancellationToken);
    }


    public Task<GenericResult<LeadDto>> ReopenLeadAsync(
        Guid id,
        string? note,
        string? version,
        CancellationToken cancellationToken = default)
    {
        return TransitionAsync(
            id,
            version,
            lead => lead.Status == LeadStatus.Unqualified
                ? null
                : LeadErrors.InvalidTransition,
            lead =>
            {
                lead.Status = LeadStatus.Contacted;
                AppendNote(lead, note);
            },
            cancellationToken);
    }

    private static Expression<Func<Lead, bool>> BuildPredicate(GetLeadsQueryDto query)
    {
        var search = query.Search?.Trim();
        var source = query.Source?.Trim();

        return lead =>
            (!query.Status.HasValue || lead.Status == query.Status.Value) &&
            (string.IsNullOrEmpty(source) ||
             (lead.Source != null && lead.Source.Contains(source))) &&
            (!query.OwnerId.HasValue || lead.OwnerId == query.OwnerId.Value) &&
            (!query.CreatedFrom.HasValue || lead.CreatedAt >= query.CreatedFrom.Value) &&
            (!query.CreatedTo.HasValue || lead.CreatedAt <= query.CreatedTo.Value) &&
            (string.IsNullOrEmpty(search) ||
             (lead.FirstName + " " + lead.LastName).Contains(search) ||
             (lead.CompanyName != null && lead.CompanyName.Contains(search)) ||
             (lead.Email != null && lead.Email.Contains(search)) ||
             (lead.PhoneNumber != null && lead.PhoneNumber.Contains(search)));
    }

    private static IOrderedQueryable<Lead> ApplySorting(
        IQueryable<Lead> leads,
        string? sortBy,
        bool descending)
    {
        return (sortBy?.Trim().ToLowerInvariant(), descending) switch
        {
            ("name", false) => leads.OrderBy(lead => lead.FirstName).ThenBy(lead => lead.LastName),
            ("name", true) => leads.OrderByDescending(lead => lead.FirstName).ThenByDescending(lead => lead.LastName),

            ("status", false) => leads.OrderBy(lead => lead.Status),
            ("status", true) => leads.OrderByDescending(lead => lead.Status),

            (_, false) => leads.OrderBy(lead => lead.CreatedAt),
            _ => leads.OrderByDescending(lead => lead.CreatedAt)
        };
    }
    private static void AppendNote(Lead lead, string? note)
    {
        if (string.IsNullOrWhiteSpace(note))
            return;
        lead.Notes = string.IsNullOrWhiteSpace(lead.Notes) ? note.Trim() : $"{lead.Notes}{Environment.NewLine}{note.Trim()}";
    }

    private static bool HasContactInfo(string? email, string? phone)
    {
        return !string.IsNullOrWhiteSpace(email) || !string.IsNullOrWhiteSpace(phone);
    }
    
    private async Task<GenericResult<LeadDto>> TransitionAsync(
        Guid id,
        string? version,
        Func<Lead, string?> validate,
        Action<Lead> apply,
        CancellationToken cancellationToken)
    {
        var lead = await _repository.GetByIdForUpdateAsync(id, cancellationToken);
        if (lead is null)
            return GenericResult<LeadDto>.Failure(LeadErrors.NotFound);

        if (string.IsNullOrWhiteSpace(version))
            return GenericResult<LeadDto>.Failure("Invalid version.");

        byte[] requestedVersion;
        try
        {
            requestedVersion = Convert.FromBase64String(version);
        }
        catch (FormatException)
        {
            return GenericResult<LeadDto>.Failure("Invalid version.");
        }

        if (!lead.RowVersion.SequenceEqual(requestedVersion))
            return GenericResult<LeadDto>.Failure(LeadErrors.VersionConflict);

        _repository.SetOriginalRowVersion(lead, requestedVersion);

        var validationError = validate(lead);
        if (validationError is not null)
            return GenericResult<LeadDto>.Failure(validationError);

        apply(lead);

        try
        {
            await _repository.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            return GenericResult<LeadDto>.Failure(LeadErrors.VersionConflict);
        }

        return GenericResult<LeadDto>.Success(_mapper.Map<LeadDto>(lead));
    }

}
