using ERP.Application.Repositories.Operations;
using ERP.Domain.Entities.Operations;
using ERP.Domain.Entities.Organization;
using ERP.Domain.Enums;
using ERP.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ERP.Infrastructure.Persistence.Repositories.Operations;

public class TaskItemRepository : GenericRepository<TaskItem>, ITaskItemRepository
{
    private readonly FinoraDbContext _context;

    public TaskItemRepository(FinoraDbContext context) : base(context)
    {
        _context = context;
    }

    public Task<TaskItem?> GetDetailsAsync(Guid id, CancellationToken ct = default)
    {
        return _context.TaskItems
            .Include(t => t.Assignment)
            .Include(t => t.Assignee)
            .FirstOrDefaultAsync(t => t.Id == id, ct);
    }

    public Task<bool> AssignmentExistsAsync(Guid id, CancellationToken ct = default)
    {
        return _context.Assignments.AnyAsync(a => a.Id == id, ct);
    }

    public Task<bool> AssignmentIsActiveAsync(Guid id, CancellationToken ct = default)
    {
        return _context.Assignments.AnyAsync(
            a => a.Id == id &&
                 (a.Status == AssignmentStatus.InProgress ||
                  a.Status == AssignmentStatus.Planned),
            ct);
    }

    public async Task<Guid?> GetAssignmentManagerIdAsync(Guid assignmentId, CancellationToken ct = default)
    {
        return await _context.Assignments
            .Where(a => a.Id == assignmentId)
            .Select(a => a.ManagerId)
            .FirstOrDefaultAsync(ct);
    }

    public Task<bool> EmployeeIsActiveAsync(Guid id, CancellationToken ct = default)
    {
        return _context.Employees.AnyAsync(
            e => e.Id == id && e.IsActive && !e.IsDeleted, ct);
    }

    public async Task<IReadOnlyList<TaskStatusHistory>> GetStatusHistoryAsync(
        Guid taskId, CancellationToken ct = default)
    {
        return await _context.TaskStatusHistories
            .AsNoTracking()
            .Include(h => h.ChangedByEmployee)
            .Where(h => h.TaskItemId == taskId)
            .OrderByDescending(h => h.ChangedAt)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Employee>> GetWorkloadAsync(
        CancellationToken ct = default)
    {
        return await _context.Employees
            .AsNoTracking()
            .Where(e => e.IsActive && !e.IsDeleted)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<TaskItem>> GetTasksForWorkloadAsync(
        CancellationToken ct = default)
    {
        return await _context.TaskItems
            .AsNoTracking()
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Employee>> GetWorkloadForManagerAsync(
        Guid managerId, CancellationToken ct = default)
    {
        var assigneeIds = _context.TaskItems
            .AsNoTracking()
            .Where(t => t.AssigneeId != null && t.Assignment.ManagerId == managerId)
            .Select(t => t.AssigneeId!.Value);

        return await _context.Employees
            .AsNoTracking()
            .Where(e => e.IsActive && !e.IsDeleted && assigneeIds.Contains(e.Id))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<TaskItem>> GetTasksForWorkloadByManagerAsync(
        Guid managerId, CancellationToken ct = default)
    {
        return await _context.TaskItems
            .AsNoTracking()
            .Where(t => t.Assignment.ManagerId == managerId)
            .ToListAsync(ct);
    }

    public async Task AddHistoryAsync(
        TaskStatusHistory history, CancellationToken ct = default)
    {
        await _context.TaskStatusHistories.AddAsync(history, ct);
    }
}