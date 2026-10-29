using ERP.Infrastructure.Persistence.Context;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace ERP.API.HealthChecks;

public class DatabaseHealthCheck : IHealthCheck
{
    private readonly FinoraDbContext _dbcontext;

    public DatabaseHealthCheck(FinoraDbContext dbcontext)
    {
        _dbcontext = dbcontext;
    }
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = new CancellationToken())
    {
        try
        {
            var canConnect = await _dbcontext.Database
                .CanConnectAsync(cancellationToken);
            if (canConnect)
            {
                return HealthCheckResult.Healthy();
            }

            return HealthCheckResult.Unhealthy("Can't connect to database");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            return HealthCheckResult.Unhealthy("Can't connect to database");
        }
    }
}