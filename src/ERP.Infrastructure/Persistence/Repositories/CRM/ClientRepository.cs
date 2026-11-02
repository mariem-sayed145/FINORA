using ERP.Application.Repositories.CRM;
using ERP.Domain.Entities.CRM;
using ERP.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ERP.Infrastructure.Persistence.Repositories.CRM;

public class ClientRepository :
    GenericRepository<Client>,IClientRepository
{
    private readonly FinoraDbContext _context;

    public ClientRepository(FinoraDbContext context) : base(context)
    {
        _context = context;
    }

    public async Task<(int ContractCount, int InvoiceCount, int OpportunityCount)> GetRelatedCountsAsync(
        Guid clientId,
        CancellationToken cancellationToken = default)
    {
        var contractCount = await _context.Contracts
            .CountAsync(contract => contract.ClientId == clientId, cancellationToken);
        var invoiceCount = await _context.Invoices
            .CountAsync(invoice => invoice.ClientId == clientId, cancellationToken);
        var opportunityCount = await _context.Opportunities
            .CountAsync(opportunity => opportunity.ClientId == clientId, cancellationToken);

        return (contractCount, invoiceCount, opportunityCount);
    }

    public async Task<bool> HasProtectedHistoryAsync(
        Guid clientId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Contracts
                   .AnyAsync(contract => contract.ClientId == clientId, cancellationToken)
               || await _context.Invoices
                   .AnyAsync(invoice => invoice.ClientId == clientId, cancellationToken);
    }
}
