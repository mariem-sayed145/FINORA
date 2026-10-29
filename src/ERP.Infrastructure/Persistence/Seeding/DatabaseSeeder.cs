using ERP.Infrastructure.Persistence.Context;

namespace ERP.Infrastructure.Persistence.Seeding;

public sealed class DatabaseSeeder(IEnumerable<IEntitySeeding> seeders)
{
    public async Task SeedAsync(FinoraDbContext context, CancellationToken cancellationToken = default)
    {
        foreach (var seeder in seeders)
            await seeder.SeedAsync(context, cancellationToken);
    }
}
