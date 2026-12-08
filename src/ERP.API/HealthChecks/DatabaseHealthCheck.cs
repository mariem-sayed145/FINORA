using ERP.Infrastructure.Persistence.Context;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace ERP.API.HealthChecks;

/// <summary>Checks whether the configured application database can be reached.</summary>
public class DatabaseHealthCheck : IHealthCheck
{
    private readonly FinoraDbContext _dbcontext;

    /// <summary>Creates the check with the application's EF Core context.</summary>
    /// <param name="dbcontext">Database context used for the connectivity check.</param>
    public DatabaseHealthCheck(FinoraDbContext dbcontext)
    {
        _dbcontext = dbcontext;
    }
    /// <summary>Reports healthy when the database accepts a connection.</summary>
    /// <param name="context">Health-check execution context.</param>
    /// <param name="cancellationToken">Cancels the connectivity check.</param>
    /// <returns>The database health result without sensitive connection details.</returns>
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
