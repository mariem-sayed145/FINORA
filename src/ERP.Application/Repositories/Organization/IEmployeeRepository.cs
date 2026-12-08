using ERP.Domain.Entities.Organization;
using ERP.Application.Common.Models;

namespace ERP.Application.Repositories.Organization;

public interface IEmployeeRepository : IGenericRepository<Employee>
{
    Task<Employee?> GetByIdWithDetailsAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<bool> EmployeeNumberExistsAsync(
        string employeeNumber,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default);

    Task<bool> EmailExistsAsync(
        string email,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default);

    Task<bool> WouldCreateManagerCycleAsync(
        Guid employeeId,
        Guid managerId,
        CancellationToken cancellationToken = default);

    /// <summary>Returns an employee's open tasks, limited to a manager's direct-report scope when supplied.</summary>
    Task<PaginatedList<EmployeeOpenTaskRow>?> GetOpenTasksAsync(
        Guid employeeId, Guid? managerId, int pageNumber, int pageSize,
        string sortBy, bool descending, CancellationToken cancellationToken = default);
}
