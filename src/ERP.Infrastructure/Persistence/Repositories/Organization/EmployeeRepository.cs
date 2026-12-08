using ERP.Application.Repositories.Organization;
using ERP.Application.Common.Models;
using ERP.Domain.Entities.Organization;
using ERP.Domain.Enums;
using ERP.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ERP.Infrastructure.Persistence.Repositories.Organization;

public class EmployeeRepository : GenericRepository<Employee>, IEmployeeRepository
{
    private readonly FinoraDbContext _context;

    public EmployeeRepository(FinoraDbContext context) : base(context)
    {
        _context = context;
    }

    public async Task<Employee?> GetByIdWithDetailsAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await _context.Employees
            .AsNoTracking()
            .Include(e => e.Department)
            .Include(e => e.Manager)
            .FirstOrDefaultAsync(e => e.Id == id && !e.IsDeleted, cancellationToken);
    }

    public async Task<bool> EmployeeNumberExistsAsync(
        string employeeNumber,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default)
    {
        return await _context.Employees
            .AnyAsync(e =>
                e.EmployeeNumber == employeeNumber &&
                !e.IsDeleted &&
                (!excludeId.HasValue || e.Id != excludeId.Value),
                cancellationToken);
    }

    public async Task<bool> EmailExistsAsync(
        string email,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default)
    {
        return await _context.Employees
            .AnyAsync(e =>
                e.Email == email &&
                !e.IsDeleted &&
                (!excludeId.HasValue || e.Id != excludeId.Value),
                cancellationToken);
    }

    public async Task<bool> WouldCreateManagerCycleAsync(
        Guid employeeId,
        Guid managerId,
        CancellationToken cancellationToken = default)
    {
        // نمشي لأعلى من المدير: لو وصلنا للموظف → دورة
        var currentId = managerId;
        var guard = 0;

        while (guard++ < 50)
        {
            if (currentId == employeeId)
                return true;

            var manager = await _context.Employees
                .AsNoTracking()
                .Where(e => e.Id == currentId && !e.IsDeleted)
                .Select(e => new { e.ManagerId })
                .FirstOrDefaultAsync(cancellationToken);

            if (manager?.ManagerId is null)
                return false;

            currentId = manager.ManagerId.Value;
        }

        return true; // حماية من loop لا نهائي
    }

    public async Task<PaginatedList<EmployeeOpenTaskRow>?> GetOpenTasksAsync(
        Guid employeeId, Guid? managerId, int pageNumber, int pageSize,
        string sortBy, bool descending, CancellationToken cancellationToken = default)
    {
        var employeeQuery = _context.Employees.AsNoTracking()
            .Where(employee => employee.Id == employeeId && !employee.IsDeleted);
        if (managerId.HasValue)
            employeeQuery = employeeQuery.Where(employee => employee.ManagerId == managerId.Value);

        if (!await employeeQuery.AnyAsync(cancellationToken))
            return null;

        var tasks = _context.TaskItems.AsNoTracking()
            .Where(task => task.AssigneeId == employeeId &&
                           task.Status != ERP.Domain.Enums.TaskStatus.Completed &&
                           task.Status != ERP.Domain.Enums.TaskStatus.Cancelled);
        if (managerId.HasValue)
            tasks = tasks.Where(task => task.Assignment.ManagerId == managerId.Value);

        var totalCount = await tasks.CountAsync(cancellationToken);
        IOrderedQueryable<ERP.Domain.Entities.Operations.TaskItem> ordered;
        if (sortBy.Equals("priority", StringComparison.OrdinalIgnoreCase))
        {
            ordered = descending
                ? tasks.OrderByDescending(task => task.Priority).ThenByDescending(task => task.Id)
                : tasks.OrderBy(task => task.Priority).ThenBy(task => task.Id);
        }
        else
        {
            ordered = descending
                ? tasks.OrderBy(task => task.DueAt == null).ThenByDescending(task => task.DueAt).ThenByDescending(task => task.Id)
                : tasks.OrderBy(task => task.DueAt == null).ThenBy(task => task.DueAt).ThenBy(task => task.Id);
        }

        var rows = await ordered.Skip((pageNumber - 1) * pageSize).Take(pageSize)
            .Select(task => new EmployeeOpenTaskRow(
                task.Id, task.Title, task.AssignmentId, task.Assignment.Name,
                task.Status, task.Priority, task.DueAt))
            .ToListAsync(cancellationToken);

        return new PaginatedList<EmployeeOpenTaskRow>(rows, totalCount, pageNumber, pageSize);
    }
}
