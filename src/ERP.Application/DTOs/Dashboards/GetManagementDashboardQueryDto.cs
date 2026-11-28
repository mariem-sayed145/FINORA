namespace ERP.Application.DTOs.Dashboards;

public sealed class GetManagementDashboardQueryDto
{
    /// <summary>Inclusive start of the reporting period (yyyy-MM-dd). Defaults to January 1st of the current year.</summary>
    public DateOnly? From { get; set; }

    /// <summary>Inclusive end of the reporting period (yyyy-MM-dd). Defaults to today (UTC).</summary>
    public DateOnly? To { get; set; }
}
