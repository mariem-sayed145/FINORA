using ERP.Domain.Entities.Services;
using ERP.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ERP.Infrastructure.Persistence.Seeding;

public sealed class ServiceSeeding : IEntitySeeding
{
    public async Task SeedAsync(FinoraDbContext context, CancellationToken cancellationToken = default)
    {
        var rows = await JsonSeedReader.ReadAsync<ServiceSeedRow>("services.json", cancellationToken);
        var existingCodes = await context.Services
            .IgnoreQueryFilters()
            .Select(service => service.Code)
            .ToListAsync(cancellationToken);
        var codeSet = existingCodes.ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var row in rows)
        {
            if (!codeSet.Add(row.Code))
                continue;

            context.Services.Add(new Service
            {
                Id = row.Id,
                Code = row.Code,
                Name = row.Name,
                Description = row.Description,
                Category = row.Category,
                IsActive = row.IsActive,
                CreatedAt = DateTime.UtcNow
            });
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    private sealed record ServiceSeedRow(
        Guid Id,
        string Code,
        string Name,
        string? Description,
        string? Category,
        bool IsActive);
}
