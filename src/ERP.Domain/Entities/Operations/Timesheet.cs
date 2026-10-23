using ERP.Domain.Common;
using ERP.Domain.Entities.Organization;
using ERP.Domain.Enums;

namespace ERP.Domain.Entities.Operations;

public class Timesheet : AuditableEntity
{
    public DateOnly WorkDate { get; set; }
    public decimal Hours { get; set; }
    public string? Description { get; set; }
    public TimesheetStatus Status { get; set; } = TimesheetStatus.Draft;

    public Guid EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;

    public Guid TaskItemId { get; set; }
    public TaskItem TaskItem { get; set; } = null!;
}