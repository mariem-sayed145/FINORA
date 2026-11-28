using ERP.Application.Repositories.Organization;
using ERP.Domain.Entities.Organization;
using ERP.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ERP.Infrastructure.Persistence.Repositories.Organization;

public class DepartmentRepository : GenericRepository<Department>, IDepartmentRepository
{
    private readonly FinoraDbContext _context;

    public DepartmentRepository(FinoraDbContext context) : base(context)
    {
        _context = context;
    }

    public async Task<Department?> GetByIdWithParentAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await _context.Departments
            .AsNoTracking()
            .Include(d => d.ParentDepartment)
            .FirstOrDefaultAsync(d => d.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<Department>> GetAllWithParentAsync(
        CancellationToken cancellationToken = default)
    {
        return await _context.Departments
            .AsNoTracking()
            .Include(d => d.ParentDepartment)
            .OrderBy(d => d.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> HasActiveEmployeesAsync(
        Guid departmentId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Employees
            .AnyAsync(e =>
                e.DepartmentId == departmentId &&
                !e.IsDeleted &&
                e.IsActive,
                cancellationToken);
    }

    public async Task<bool> CodeExistsAsync(
        string code,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default)
    {
        return await _context.Departments
            .AnyAsync(d =>
                d.Code == code &&
                (!excludeId.HasValue || d.Id != excludeId.Value),
                cancellationToken);
    }
}