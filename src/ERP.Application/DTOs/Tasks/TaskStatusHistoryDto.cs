namespace ERP.Application.DTOs.Operations.Tasks;

public sealed class TaskStatusHistoryDto
{
    public Guid Id { get; set; }

    public string? PreviousStatus { get; set; }
    public string NewStatus { get; set; } = string.Empty;

    public Guid? ChangedByEmployeeId { get; set; }
    public string? ChangedByEmployeeName { get; set; }

    public DateTime ChangedAt { get; set; }
    public string? Comment { get; set; }
}