using System.Linq.Expressions;
using ERP.Application.Common.Errors;
using ERP.Application.Common.Models;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.CRM;
using ERP.Application.Repositories.CRM;
using ERP.Application.Services.Interfaces.CRM;
using ERP.Domain.Entities.CRM;

namespace ERP.Application.Services.Implementations.CRM;

public sealed class CrmActivityServices : ICrmActivityServices
{
    private const string NoteActivityType = "Note";
    private readonly ICrmActivityRepository _repository;

    public CrmActivityServices(ICrmActivityRepository repository)
    {
        _repository = repository;
    }

    public async Task<GenericResult<CrmActivityDto>> CreateAsync(
        CreateCrmActivityDto dto,
        CancellationToken cancellationToken = default)
    {
        var entityType = NormalizeEntityType(dto.EntityType);
        if (entityType is null)
            return Failure(CrmActivityErrors.InvalidEntityType);
        if (dto.EntityId == Guid.Empty)
            return Failure(CrmActivityErrors.ParentNotFound);
        if (string.IsNullOrWhiteSpace(dto.Text))
            return Failure(CrmActivityErrors.TextRequired);

        if (!await _repository.ParentExistsAsync(entityType, dto.EntityId, cancellationToken))
            return Failure(CrmActivityErrors.ParentNotFound);

        var text = dto.Text.Trim();
        var activity = new CrmActivity
        {
            ActivityType = NoteActivityType,
            Subject = text.Length <= 200 ? text : text[..200],
            Description = text,
            ActivityDate = DateTime.UtcNow
        };

        SetParent(activity, entityType, dto.EntityId);
        await _repository.AddAsync(activity, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        return GenericResult<CrmActivityDto>.Success(ToDto(activity));
    }

    public async Task<PaginatedList<CrmActivityDto>> GetAllAsync(
        GetCrmActivitiesQueryDto query,
        CancellationToken cancellationToken = default)
    {
        var activities = await _repository.GetAllAsync(
            query.PageNumber,
            query.PageSize,
            BuildPredicate(query),
            items => ApplySorting(items, query.Descending),
            cancellationToken);

        return new PaginatedList<CrmActivityDto>(
            activities.Items.Select(ToDto).ToArray(),
            activities.TotalCount,
            activities.PageNumber,
            activities.PageSize);
    }

    public async Task<GenericResult<CrmActivityDto>> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var activity = await _repository.GetByIdAsync(id, cancellationToken);
        return activity is null
            ? Failure(CrmActivityErrors.NotFound)
            : GenericResult<CrmActivityDto>.Success(ToDto(activity));
    }

    private static Expression<Func<CrmActivity, bool>> BuildPredicate(
        GetCrmActivitiesQueryDto query)
    {
        var entityType = NormalizeEntityType(query.EntityType)?.ToLowerInvariant();

        return activity =>
            (!query.CreatedBy.HasValue || activity.CreatedBy == query.CreatedBy.Value) &&
            (!query.From.HasValue || activity.CreatedAt >= query.From.Value) &&
            (!query.To.HasValue || activity.CreatedAt <= query.To.Value) &&
            (entityType == null ||
             (entityType == "lead" && activity.LeadId.HasValue) ||
             (entityType == "opportunity" && activity.OpportunityId.HasValue) ||
             (entityType == "client" && activity.ClientId.HasValue)) &&
            (!query.EntityId.HasValue ||
             (entityType == "lead" && activity.LeadId == query.EntityId.Value) ||
             (entityType == "opportunity" && activity.OpportunityId == query.EntityId.Value) ||
             (entityType == "client" && activity.ClientId == query.EntityId.Value));
    }

    private static IOrderedQueryable<CrmActivity> ApplySorting(
        IQueryable<CrmActivity> activities,
        bool descending) => descending
        ? activities.OrderByDescending(activity => activity.CreatedAt)
            .ThenByDescending(activity => activity.Id)
        : activities.OrderBy(activity => activity.CreatedAt)
            .ThenBy(activity => activity.Id);

    private static void SetParent(CrmActivity activity, string entityType, Guid entityId)
    {
        switch (entityType)
        {
            case "Lead":
                activity.LeadId = entityId;
                break;
            case "Opportunity":
                activity.OpportunityId = entityId;
                break;
            case "Client":
                activity.ClientId = entityId;
                break;
        }
    }

    private static CrmActivityDto ToDto(CrmActivity activity)
    {
        var (entityType, entityId) = activity.LeadId.HasValue
            ? ("Lead", activity.LeadId.Value)
            : activity.OpportunityId.HasValue
                ? ("Opportunity", activity.OpportunityId.Value)
                : activity.ClientId.HasValue
                    ? ("Client", activity.ClientId.Value)
                    : (string.Empty, Guid.Empty);

        return new CrmActivityDto
        {
            Id = activity.Id,
            EntityType = entityType,
            EntityId = entityId,
            Text = activity.Description ?? activity.Subject,
            CreatedBy = activity.CreatedBy,
            CreatedAt = activity.CreatedAt
        };
    }

    private static string? NormalizeEntityType(string? entityType) =>
        entityType?.Trim().ToLowerInvariant() switch
        {
            "lead" => "Lead",
            "opportunity" => "Opportunity",
            "client" => "Client",
            _ => null
        };

    private static GenericResult<CrmActivityDto> Failure(string error) =>
        GenericResult<CrmActivityDto>.Failure(error);
}
