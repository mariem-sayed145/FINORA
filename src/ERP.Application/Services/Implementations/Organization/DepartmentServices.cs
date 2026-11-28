using System.Linq.Expressions;
using ERP.Application.Common.Models;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.Organization;
using ERP.Application.Repositories.Organization;
using ERP.Application.Services.Interfaces.Organization;
using ERP.Domain.Entities.Organization;

namespace ERP.Application.Services.Implementations.Organization;

public class DepartmentService : IDepartmentService
{
    private readonly IDepartmentRepository _repository;

    public DepartmentService(IDepartmentRepository repository)
    {
        _repository = repository;
    }

    public async Task<PaginatedList<DepartmentDto>> GetAllAsync(
        GetDepartmentsQueryDto query,
        CancellationToken cancellationToken = default)
    {
        var pageNumber = query.PageNumber < 1 ? 1 : query.PageNumber;
        var pageSize = query.PageSize < 1 ? 20 : Math.Min(query.PageSize, 100);

        Expression<Func<Department, bool>> predicate = d =>
            (string.IsNullOrEmpty(query.Search) ||
             d.Name.Contains(query.Search) ||
             d.Code.Contains(query.Search)) &&
            (!query.IsActive.HasValue || d.IsActive == query.IsActive.Value) &&
            (!query.ParentDepartmentId.HasValue || d.ParentDepartmentId == query.ParentDepartmentId);

        
        var page = await _repository.GetAllAsync(
            pageNumber,
            pageSize,
            predicate,
            q => q.OrderBy(d => d.Name),
            cancellationToken);

        var items = page.Items.Select(Map).ToList();
        return new PaginatedList<DepartmentDto>(items, page.TotalCount, page.PageNumber, page.PageSize);
    }

    public async Task<IReadOnlyList<DepartmentTreeDto>> GetHierarchyAsync(
     CancellationToken cancellationToken = default)
    {
        var all = await _repository.GetAllWithParentAsync(cancellationToken);

        var lookup = all.ToLookup(d => d.ParentDepartmentId);

        List<DepartmentTreeDto> Build(Guid? parentId)
        {
            return lookup[parentId]
                .OrderBy(d => d.Name)
                .Select(d => new DepartmentTreeDto(
                    d.Id,
                    d.Code,
                    d.Name,
                    d.Description,
                    d.IsActive,
                    Build(d.Id)))
                .ToList();
        }

        return Build(null);
    }

    public async Task<GenericResult<DepartmentDto>> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var dept = await _repository.GetByIdAsync(id, cancellationToken);
        if (dept is null)
            return GenericResult<DepartmentDto>.Failure("Department not found");

        return GenericResult<DepartmentDto>.Success(Map(dept));
    }

    public async Task<GenericResult<DepartmentDto>> CreateAsync(
        CreateDepartmentRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Code) || string.IsNullOrWhiteSpace(request.Name))
            return GenericResult<DepartmentDto>.Failure("Code and Name are required");

        var codeExists = await _repository.GetAllAsync(
            d => d.Code == request.Code.Trim(),
            q => q.OrderBy(d => d.Code),
            cancellationToken);

        if (codeExists.Count > 0)
            return GenericResult<DepartmentDto>.Failure("Department code already exists");

        if (request.ParentDepartmentId.HasValue)
        {
            var parent = await _repository.GetByIdAsync(
                request.ParentDepartmentId.Value,
                cancellationToken);

            if (parent is null)
                return GenericResult<DepartmentDto>.Failure("Parent department not found");

            if (!parent.IsActive)
                return GenericResult<DepartmentDto>.Failure("Cannot create department under an inactive parent");
        }

        var dept = new Department
        {
            Id = Guid.NewGuid(),
            Code = request.Code.Trim(),
            Name = request.Name.Trim(),
            Description = request.Description,
            ParentDepartmentId = request.ParentDepartmentId,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        await _repository.AddAsync(dept, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        return GenericResult<DepartmentDto>.Success(Map(dept));
    }

    public async Task<GenericResult<DepartmentDto>> UpdateAsync(
        Guid id,
        UpdateDepartmentRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var dept = await _repository.GetByIdForUpdateAsync(id, cancellationToken);
        if (dept is null)
            return GenericResult<DepartmentDto>.Failure("Department not found");

        if (!string.IsNullOrWhiteSpace(request.Code) && request.Code.Trim() != dept.Code)
        {
            var codeExists = await _repository.GetAllAsync(
                d => d.Code == request.Code.Trim() && d.Id != id,
                q => q.OrderBy(d => d.Code),
                cancellationToken);

            if (codeExists.Count > 0)
                return GenericResult<DepartmentDto>.Failure("Department code already exists");

            dept.Code = request.Code.Trim();
        }

        if (!string.IsNullOrWhiteSpace(request.Name))
            dept.Name = request.Name.Trim();

        if (request.Description is not null)
            dept.Description = request.Description;

        if (request.ParentDepartmentId.HasValue)
        {
            if (request.ParentDepartmentId.Value == id)
                return GenericResult<DepartmentDto>.Failure("Department cannot be its own parent");

            var parent = await _repository.GetByIdAsync(request.ParentDepartmentId.Value, cancellationToken);
            if (parent is null)
                return GenericResult<DepartmentDto>.Failure("Parent department not found");

            dept.ParentDepartmentId = request.ParentDepartmentId;
        }

        dept.UpdatedAt = DateTime.UtcNow;
        await _repository.SaveChangesAsync(cancellationToken);

        return GenericResult<DepartmentDto>.Success(Map(dept));
    }

    public async Task<Result> DeactivateAsync(
     Guid id,
     CancellationToken cancellationToken = default)
    {
        var dept = await _repository.GetByIdForUpdateAsync(id, cancellationToken);

        if (dept is null)
            return Result.Failure("Department not found");

        if (!dept.IsActive)
            return Result.Failure("Department is already inactive");

        dept.IsActive = false;
        dept.UpdatedAt = DateTime.UtcNow;

        await _repository.SaveChangesAsync(cancellationToken);

        return Result.Success;
    }

    public async Task<Result> ActivateAsync(
     Guid id,
     CancellationToken cancellationToken = default)
    {
        var dept = await _repository.GetByIdForUpdateAsync(id, cancellationToken);

        if (dept is null)
            return Result.Failure("Department not found");

        if (dept.IsActive)
            return Result.Failure("Department is already active");

        dept.IsActive = true;
        dept.UpdatedAt = DateTime.UtcNow;

        await _repository.SaveChangesAsync(cancellationToken);

        return Result.Success;
    }

    private static DepartmentDto Map(Department d) => new(
        d.Id,
        d.Code,
        d.Name,
        d.Description,
        d.ParentDepartmentId,
        d.ParentDepartment?.Name,
        d.IsActive,
        d.CreatedAt);
}