namespace ERP.Application.DTOs.Dashboards;

public sealed class GetEmployeeDashboardQueryDto
{
    /// <summary>
    /// Temporary: the employee whose own dashboard is requested.
    /// TODO(auth): remove once authentication exists; the id will come from the signed-in user.
    /// </summary>
    public Guid? EmployeeId { get; init; }
}
