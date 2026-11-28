using ERP.Domain.Entities.BackgroundProcessing;

namespace ERP.Application.Repositories.BackgroundProcessing;

/// <summary>
/// Persistence contract for <see cref="BackgroundJob"/>.
/// </summary>
public interface IBackgroundJobRepository : IGenericRepository<BackgroundJob>
{
}
