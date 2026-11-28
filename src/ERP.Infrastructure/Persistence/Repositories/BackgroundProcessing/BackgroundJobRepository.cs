using ERP.Application.Repositories.BackgroundProcessing;
using ERP.Domain.Entities.BackgroundProcessing;
using ERP.Infrastructure.Persistence.Context;

namespace ERP.Infrastructure.Persistence.Repositories.BackgroundProcessing;

/// <summary>
/// EF Core implementation of <see cref="IBackgroundJobRepository"/>.
/// </summary>
public sealed class BackgroundJobRepository
    : GenericRepository<BackgroundJob>, IBackgroundJobRepository
{
    public BackgroundJobRepository(FinoraDbContext context) : base(context)
    {
    }
}
