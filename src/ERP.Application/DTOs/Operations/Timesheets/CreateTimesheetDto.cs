namespace ERP.Application.DTOs.Operations.Timesheets;

public class CreateTimesheetDto
{
    public Guid EmployeeId { get; set; }
    public Guid TaskItemId { get; set; }
    public DateOnly WorkDate { get; set; }
    public decimal Hours { get; set; }
    public string? Description { get; set; }
}