using ERP.Domain.Enums;

namespace ERP.Application.DTOs.Operations.Timesheets;

public class GetTimesheetsQueryDto
{
    public Guid? EmployeeId { get; set; }
    public Guid? TaskItemId { get; set; }

    public TimesheetStatus? Status { get; set; }

    public DateOnly? DateFrom { get; set; }
    public DateOnly? DateTo { get; set; }

    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;

    public string? SortBy { get; set; }
    public bool Descending { get; set; } = true;
}