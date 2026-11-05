using ERP.Domain.Entities.Operations;

namespace ERP.Application.Repositories.Operations;

public interface IAssignmentRepository : IGenericRepository<Assignment>
{
    Task<Assignment?> GetByIdWithDetailsAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<bool> ContractExistsAsync(
        Guid contractId,
        CancellationToken cancellationToken = default);

    Task<bool> ManagerExistsAsync(
        Guid managerId,
        CancellationToken cancellationToken = default);

    Task<bool> ContractIsActiveAsync(
        Guid contractId,
        CancellationToken cancellationToken = default);

    Task<bool> ContractedServiceIsAvailableForContractAsync(
        Guid contractId,
        Guid contractedServiceId,
        CancellationToken cancellationToken = default);

    Task<bool> HasOpenAssignmentsForContractServiceAsync(
        Guid contractId,
        Guid contractedServiceId,
        CancellationToken cancellationToken = default);

    Task<bool> ManagerIsActiveAsync(
        Guid managerId,
        CancellationToken cancellationToken = default);

    Task<bool> HasIncompleteTasksAsync(
        Guid assignmentId,
        CancellationToken cancellationToken = default);
}
