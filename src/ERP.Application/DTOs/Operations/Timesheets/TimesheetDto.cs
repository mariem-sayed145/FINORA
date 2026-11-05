namespace ERP.Application.DTOs.Operations.Timesheets;

public class TimesheetDto
{
    public Guid Id { get; set; }
    public Guid EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;

    public Guid TaskItemId { get; set; }
    public string TaskTitle { get; set; } = string.Empty;
    public string? AssignmentName { get; set; }

    public DateOnly WorkDate { get; set; }
    public decimal Hours { get; set; }
    public string? Description { get; set; }
    public string Status { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
    public string Version { get; set; } = string.Empty;
}