using ERP.Domain.Entities.CRM;
using ERP.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ERP.Infrastructure.Persistence.Seeding;

public sealed class ClientSeeding : IEntitySeeding
{
    public async Task SeedAsync(
        FinoraDbContext context,
        CancellationToken cancellationToken = default)
    {
        var rows = await JsonSeedReader.ReadAsync<ClientSeedRow>(
            "clients.json",
            cancellationToken);

        var existingClients = await context.Clients
            .IgnoreQueryFilters()
            .Select(client => new
            {
                client.Id,
                client.Email,
                client.TaxNumber
            })
            .ToListAsync(cancellationToken);

        var existingIds = existingClients
            .Select(client => client.Id)
            .ToHashSet();
        var existingEmails = existingClients
            .Where(client => !string.IsNullOrWhiteSpace(client.Email))
            .Select(client => client.Email!)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var existingTaxNumbers = existingClients
            .Where(client => !string.IsNullOrWhiteSpace(client.TaxNumber))
            .Select(client => client.TaxNumber!)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var row in rows)
        {
            if (existingIds.Contains(row.Id) ||
                (!string.IsNullOrWhiteSpace(row.Email) && existingEmails.Contains(row.Email)) ||
                (!string.IsNullOrWhiteSpace(row.TaxNumber) && existingTaxNumbers.Contains(row.TaxNumber)))
            {
                continue;
            }

            context.Clients.Add(new Client
            {
                Id = row.Id,
                Name = row.Name,
                LegalName = row.LegalName,
                TaxNumber = row.TaxNumber,
                Email = row.Email,
                PhoneNumber = row.PhoneNumber,
                Address = row.Address,
                Industry = row.Industry,
                IsActive = row.IsActive,
                IsDeleted = false,
                CreatedAt = DateTime.UtcNow
            });

            existingIds.Add(row.Id);
            if (!string.IsNullOrWhiteSpace(row.Email))
                existingEmails.Add(row.Email);
            if (!string.IsNullOrWhiteSpace(row.TaxNumber))
                existingTaxNumbers.Add(row.TaxNumber);
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    private sealed record ClientSeedRow(
        Guid Id,
        string Name,
        string? LegalName,
        string? TaxNumber,
        string? Email,
        string? PhoneNumber,
        string? Address,
        string? Industry,
        bool IsActive);
}
