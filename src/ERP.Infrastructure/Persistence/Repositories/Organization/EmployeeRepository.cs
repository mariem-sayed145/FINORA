using ERP.Application.Repositories.Organization;
using ERP.Domain.Entities.Organization;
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
}