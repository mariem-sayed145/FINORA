using ERP.Domain.Entities.Organization;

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
}