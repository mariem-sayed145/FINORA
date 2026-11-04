using ERP.Application.Common.Models;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.Operations.Tasks;

namespace ERP.Application.Services.Interfaces.Operations;

public interface ITaskItemServices
{
    Task<PaginatedList<TaskDto>> GetAllAsync(
        GetTasksQueryDto query, CancellationToken ct = default);

    Task<GenericResult<TaskDto>> CreateAsync(
        CreateTaskDto dto, CancellationToken ct = default);

    Task<GenericResult<TaskDto>> GetByIdAsync(
        Guid id, CancellationToken ct = default);

    Task<GenericResult<TaskDto>> UpdateAsync(
        Guid id, UpdateTaskDto dto, CancellationToken ct = default);

    Task<GenericResult<TaskDto>> AssignAsync(
        Guid id, AssignTaskDto dto, CancellationToken ct = default);

    Task<GenericResult<TaskDto>> UpdateStatusAsync(
        Guid id, UpdateTaskStatusDto dto, CancellationToken ct = default);

    Task<GenericResult<IReadOnlyList<TaskStatusHistoryDto>>> GetStatusHistoryAsync(
        Guid id, CancellationToken ct = default);

    Task<IReadOnlyList<EmployeeWorkloadDto>> GetWorkloadAsync(
        CancellationToken ct = default);
}