using ERP.Application.Repositories.Services;
using ERP.Domain.Entities.Services;
using ERP.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ERP.Infrastructure.Persistence.Repositories.Services;

public sealed class ServiceContractRepository
    : GenericRepository<ContractService>, IServiceContractRepository
{
    private readonly FinoraDbContext _context;

    public ServiceContractRepository(FinoraDbContext context) : base(context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<ContractService>> GetByContractIdAsync(
        Guid contractId,
        CancellationToken cancellationToken = default) =>
        await _context.ContractServices
            .AsNoTracking()
            .Include(item => item.Service)
            .Where(item => item.ContractId == contractId)
            .OrderBy(item => item.Service.Name)
            .ToListAsync(cancellationToken);

    public Task<ContractService?> GetByIdAndContractAsync(
        Guid contractId,
        Guid contractedServiceId,
        bool tracked = false,
        CancellationToken cancellationToken = default)
    {
        IQueryable<ContractService> query = _context.ContractServices;
        if (!tracked)
            query = query.AsNoTracking();

        return query
            .Include(item => item.Service)
            .FirstOrDefaultAsync(
                item => item.ContractId == contractId && item.Id == contractedServiceId,
                cancellationToken);
    }

    public Task<bool> ExistsForContractAsync(
        Guid contractId,
        Guid serviceId,
        Guid? excludedContractedServiceId = null,
        CancellationToken cancellationToken = default) =>
        _context.ContractServices.AnyAsync(
            item => item.ContractId == contractId &&
                    item.ServiceId == serviceId &&
                    (!excludedContractedServiceId.HasValue ||
                     item.Id != excludedContractedServiceId.Value),
            cancellationToken);

    public void Remove(ContractService contractedService) =>
        _context.ContractServices.Remove(contractedService);
}
