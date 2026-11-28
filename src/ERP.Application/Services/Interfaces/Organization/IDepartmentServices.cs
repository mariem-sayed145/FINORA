using ERP.Application.Common.Models;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.Organization;

namespace ERP.Application.Services.Interfaces.Organization;

public interface IDepartmentService
{
    Task<PaginatedList<DepartmentDto>> GetAllAsync(
        GetDepartmentsQueryDto query,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DepartmentTreeDto>> GetHierarchyAsync(
    CancellationToken cancellationToken = default);

    Task<GenericResult<DepartmentDto>> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<GenericResult<DepartmentDto>> CreateAsync(
        CreateDepartmentRequestDto request,
        CancellationToken cancellationToken = default);

    Task<GenericResult<DepartmentDto>> UpdateAsync(
        Guid id,
        UpdateDepartmentRequestDto request,
        CancellationToken cancellationToken = default);

    Task<Result> DeactivateAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Result> ActivateAsync(Guid id, CancellationToken cancellationToken = default);
}