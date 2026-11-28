namespace ERP.Application.DTOs.Dashboards;

public sealed class GetManagerDashboardQueryDto
{
    /// <summary>
    /// Temporary: the manager whose dashboard is requested.
    /// TODO(auth): remove once authentication exists; the id will come from the signed-in user.
    /// </summary>
    public Guid? EmployeeId { get; init; }
}
