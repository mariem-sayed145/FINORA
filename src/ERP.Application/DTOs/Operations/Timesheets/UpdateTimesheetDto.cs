namespace ERP.Application.DTOs.Operations.Timesheets;

public class UpdateTimesheetDto
{
    public DateOnly WorkDate { get; set; }
    public decimal Hours { get; set; }
    public string? Description { get; set; }
    public string? Version { get; set; }
}