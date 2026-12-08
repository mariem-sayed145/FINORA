using System.Linq.Expressions;
using ERP.Application.Common.Models;
using ERP.Application.Repositories;
using ERP.Domain.Entities.Operations;

namespace ERP.Application.Repositories.Operations;

public interface ITimeSheetRepository : IGenericRepository<Timesheet>
{
    Task<Timesheet?> GetDetailsAsync(
        Guid id,
        CancellationToken ct = default);

    Task<PaginatedList<Timesheet>> GetAllWithDetailsAsync(
        int pageNumber,
        int pageSize,
        Expression<Func<Timesheet, bool>>? predicate = null,
        Func<IQueryable<Timesheet>, IOrderedQueryable<Timesheet>>? orderBy = null,
        CancellationToken ct = default);

    Task<bool> EmployeeExistsAsync(
        Guid employeeId,
        CancellationToken ct = default);

    Task<bool> EmployeeIsActiveAsync(
        Guid employeeId,
        CancellationToken ct = default);

    Task<bool> TaskAssignedToEmployeeAsync(
        Guid taskId,
        Guid employeeId,
        CancellationToken ct = default);

    Task<Guid?> GetTaskAssignmentManagerIdAsync(
        Guid taskId,
        CancellationToken ct = default);
}