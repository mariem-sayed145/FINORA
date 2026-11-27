using ERP.Application.Repositories.Operations;
using ERP.Domain.Entities.Operations;
using ERP.Domain.Enums;
using ERP.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using AssignmentTaskStatus = ERP.Domain.Enums.TaskStatus;

namespace ERP.Infrastructure.Persistence.Repositories.Operations;

public class AssignmentRepository
    : GenericRepository<Assignment>, IAssignmentRepository
{
    private readonly FinoraDbContext _context;

    public AssignmentRepository(FinoraDbContext context)
        : base(context)
    {
        _context = context;
    }

    public async Task<Assignment?> GetByIdWithDetailsAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await _context.Assignments
            .AsNoTracking()
            .Include(a => a.Contract)
            .Include(a => a.Manager)
            .Include(a => a.Tasks)
            .FirstOrDefaultAsync(
                a => a.Id == id,
                cancellationToken);
    }

    public Task<bool> ContractExistsAsync(
        Guid contractId,
        CancellationToken cancellationToken = default)
    {
        return _context.Contracts.AnyAsync(
            c => c.Id == contractId,
            cancellationToken);
    }

    public Task<bool> ManagerExistsAsync(
        Guid managerId,
        CancellationToken cancellationToken = default)
    {
        return _context.Employees.AnyAsync(
            e => e.Id == managerId,
            cancellationToken);
    }

    public Task<bool> ContractIsActiveAsync(
        Guid contractId,
        CancellationToken cancellationToken = default)
    {
        return _context.Contracts.AnyAsync(
            c => c.Id == contractId &&
                 c.Status == ContractStatus.Active,
            cancellationToken);
    }

    public Task<bool> ContractedServiceIsAvailableForContractAsync(
        Guid contractId,
        Guid contractedServiceId,
        CancellationToken cancellationToken = default)
    {
        return _context.ContractServices.AnyAsync(
            cs => cs.Id == contractedServiceId && cs.ContractId == contractId &&
                  cs.Status != ContractedServiceStatus.Cancelled &&
                  cs.Status != ContractedServiceStatus.Completed,
            cancellationToken);
    }

    public Task<bool> HasOpenAssignmentsForContractServiceAsync(
        Guid contractId,
        Guid contractedServiceId,
        CancellationToken cancellationToken = default)
    {
        return _context.Assignments.AnyAsync(
            assignment => assignment.ContractId == contractId &&
                (assignment.ContractServiceId == contractedServiceId ||
                 assignment.ContractServiceId == null) &&
                (assignment.Status == AssignmentStatus.Planned ||
                 assignment.Status == AssignmentStatus.InProgress ||
                 assignment.Status == AssignmentStatus.OnHold),
            cancellationToken);
    }

    public Task<bool> ManagerIsActiveAsync(
        Guid managerId,
        CancellationToken cancellationToken = default)
    {
        return _context.Employees.AnyAsync(
            e => e.Id == managerId &&
                 e.IsActive &&
                 !e.IsDeleted,
            cancellationToken);
    }

    public Task<bool> HasIncompleteTasksAsync(
    Guid assignmentId,
    CancellationToken cancellationToken = default)
    {
        return _context.TaskItems.AnyAsync(
            t => t.AssignmentId == assignmentId &&
                 t.Status != AssignmentTaskStatus.Completed &&
                 t.Status != AssignmentTaskStatus.Cancelled,
            cancellationToken);
    } 
}
