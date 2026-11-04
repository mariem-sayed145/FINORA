namespace ERP.Application.DTOs.Operations;

public sealed class AssignmentProgressDto
{
    public Guid AssignmentId { get; set; }
    public string AssignmentName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;

    public int TotalTasks { get; set; }
    public int CompletedTasks { get; set; }
    public int RemainingTasks { get; set; }

    public decimal ProgressPercentage { get; set; }
}