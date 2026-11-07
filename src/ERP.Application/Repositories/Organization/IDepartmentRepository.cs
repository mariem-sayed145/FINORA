using ERP.Domain.Entities.Organization;

namespace ERP.Application.Repositories.Organization;

public interface IDepartmentRepository : IGenericRepository<Department>
{
    Task<Department?> GetByIdWithParentAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Department>> GetAllWithParentAsync(
        CancellationToken cancellationToken = default);

    Task<bool> HasActiveEmployeesAsync(
        Guid departmentId,
        CancellationToken cancellationToken = default);

    Task<bool> CodeExistsAsync(
        string code,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default);
}