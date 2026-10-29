using ERP.Infrastructure.Persistence.Context;

namespace ERP.Infrastructure.Persistence.Seeding;

public interface IEntitySeeding
{
    Task SeedAsync(FinoraDbContext context, CancellationToken cancellationToken = default);
}
