using ERP.Application.Common.Models;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.Organization;

namespace ERP.Application.Services.Interfaces.Organization;

public interface IEmployeeService
{
    Task<PaginatedList<EmployeeDto>> GetAllAsync(
        GetEmployeesQueryDto query,
        CancellationToken cancellationToken = default);

    Task<GenericResult<EmployeeDto>> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<GenericResult<EmployeeDto>> CreateAsync(
        CreateEmployeeRequestDto request,
        CancellationToken cancellationToken = default);

    Task<GenericResult<EmployeeDto>> UpdateAsync(
        Guid id,
        UpdateEmployeeRequestDto request,
        CancellationToken cancellationToken = default);

    Task<Result> DeactivateAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Result> ActivateAsync(Guid id, CancellationToken cancellationToken = default);
}