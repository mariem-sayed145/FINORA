using System.Linq.Expressions;
using ERP.Application.Common.Models;
using ERP.Application.Repositories.Services;
using ERP.Domain.Entities.Services;
using ERP.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ERP.Infrastructure.Persistence.Repositories.Services;

public sealed class ContractRepository : GenericRepository<Contract>, IContractRepository
{
    private readonly FinoraDbContext _context;

    public ContractRepository(FinoraDbContext context) : base(context)
    {
        _context = context;
    }

    public async Task<PaginatedList<Contract>> GetPaginatedAsync(
        int pageNumber,
        int pageSize,
        Expression<Func<Contract, bool>>? predicate = null,
        Func<IQueryable<Contract>, IOrderedQueryable<Contract>>? orderBy = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(pageNumber, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, 1);

        IQueryable<Contract> query = _context.Contracts.AsNoTracking();
        if (predicate is not null)
            query = query.Where(predicate);

        var totalCount = await query.CountAsync(cancellationToken);
        if (orderBy is not null)
            query = orderBy(query);

        var items = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PaginatedList<Contract>(items, totalCount, pageNumber, pageSize);
    }

    public Task<Contract?> GetWithServicesAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        _context.Contracts
            .AsNoTracking()
            .Include(contract => contract.ContractServices)
                .ThenInclude(contractService => contractService.Service)
            .FirstOrDefaultAsync(contract => contract.Id == id, cancellationToken);

    public Task<Contract?> GetWithServicesForUpdateAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        _context.Contracts
            .Include(contract => contract.ContractServices)
                .ThenInclude(contractService => contractService.Service)
            .FirstOrDefaultAsync(contract => contract.Id == id, cancellationToken);
}
