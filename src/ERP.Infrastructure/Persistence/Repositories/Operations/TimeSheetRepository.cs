using System.Linq.Expressions;
using ERP.Application.Common.Models;
using ERP.Application.Repositories.Operations;
using ERP.Domain.Entities.Operations;
using ERP.Infrastructure.Persistence.Context;
using ERP.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;

namespace ERP.Infrastructure.Persistence.Repositories.Operations;

public class TimeSheetRepository
    : GenericRepository<Timesheet>, ITimeSheetRepository
{
    private readonly FinoraDbContext _context;

    public TimeSheetRepository(FinoraDbContext context)
        : base(context)
    {
        _context = context;
    }

    public async Task<Timesheet?> GetDetailsAsync(
        Guid id,
        CancellationToken ct = default)
    {
        return await _context.Timesheets
            .AsNoTracking()
            .Include(t => t.Employee)
            .Include(t => t.TaskItem)
                .ThenInclude(task => task.Assignment)
            .FirstOrDefaultAsync(t => t.Id == id, ct);
    }

    public async Task<PaginatedList<Timesheet>> GetAllWithDetailsAsync(
        int pageNumber,
        int pageSize,
        Expression<Func<Timesheet, bool>>? predicate = null,
        Func<IQueryable<Timesheet>, IOrderedQueryable<Timesheet>>? orderBy = null,
        CancellationToken ct = default)
    {
        IQueryable<Timesheet> query = _context.Timesheets
            .AsNoTracking()
            .Include(t => t.Employee)
            .Include(t => t.TaskItem)
                .ThenInclude(task => task.Assignment);

        if (predicate != null)
            query = query.Where(predicate);

        var totalCount = await query.CountAsync(ct);

        if (orderBy != null)
            query = orderBy(query);

        var items = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new PaginatedList<Timesheet>(
            items,
            totalCount,
            pageNumber,
            pageSize);
    }

    public Task<bool> EmployeeExistsAsync(
        Guid employeeId,
        CancellationToken ct = default)
    {
        return _context.Employees
            .IgnoreQueryFilters()
            .AnyAsync(e => e.Id == employeeId && !e.IsDeleted, ct);
    }

    public Task<bool> EmployeeIsActiveAsync(
        Guid employeeId,
        CancellationToken ct = default)
    {
        return _context.Employees
            .AnyAsync(e => e.Id == employeeId && e.IsActive, ct);
    }

    public Task<bool> TaskAssignedToEmployeeAsync(
        Guid taskId,
        Guid employeeId,
        CancellationToken ct = default)
    {
        return _context.TaskItems
            .AnyAsync(t =>
                t.Id == taskId &&
                t.AssigneeId == employeeId, ct);
    }

    public async Task<Guid?> GetTaskAssignmentManagerIdAsync(
        Guid taskId,
        CancellationToken ct = default)
    {
        return await _context.TaskItems
            .Where(t => t.Id == taskId)
            .Select(t => t.Assignment.ManagerId)
            .FirstOrDefaultAsync(ct);
    }
}