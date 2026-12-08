namespace ERP.Application.DTOs.Dashboards;

public sealed class GetEmployeeDashboardQueryDto
{
    /// <summary>
    /// Employee id after the API controller has constrained it to the caller or an oversight role.
    /// </summary>
    public Guid? EmployeeId { get; init; }
}
