using ERP.Application.Repositories;
using ERP.Domain.Entities.Operations;
using ERP.Domain.Enums;

namespace ERP.Application.Repositories.Operations;

public interface ITaskItemRepository : IGenericRepository<TaskItem>
{
    Task<TaskItem?> GetDetailsAsync(Guid id, CancellationToken ct = default);

    Task<bool> AssignmentExistsAsync(Guid id, CancellationToken ct = default);
    Task<bool> AssignmentIsActiveAsync(Guid id, CancellationToken ct = default);
    Task<Guid?> GetAssignmentManagerIdAsync(Guid assignmentId, CancellationToken ct = default);
    Task<bool> EmployeeIsActiveAsync(Guid id, CancellationToken ct = default);

    Task<IReadOnlyList<TaskStatusHistory>> GetStatusHistoryAsync(
        Guid taskId, CancellationToken ct = default);

    Task<IReadOnlyList<ERP.Domain.Entities.Organization.Employee>> GetWorkloadAsync(
        CancellationToken ct = default);

    Task<IReadOnlyList<TaskItem>> GetTasksForWorkloadAsync(
        CancellationToken ct = default);

    Task<IReadOnlyList<ERP.Domain.Entities.Organization.Employee>> GetWorkloadForManagerAsync(
        Guid managerId, CancellationToken ct = default);

    Task<IReadOnlyList<TaskItem>> GetTasksForWorkloadByManagerAsync(
        Guid managerId, CancellationToken ct = default);

    Task AddHistoryAsync(TaskStatusHistory history, CancellationToken ct = default);
}