namespace ERP.Application.DTOs.Operations;

public sealed class AssignmentDto
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    public string Status { get; set; } = string.Empty;

    public DateOnly? StartDate { get; set; }
    public DateOnly? DueDate { get; set; }

    public Guid ContractId { get; set; }
    public Guid? ContractServiceId { get; set; }
    public string? ContractNumber { get; set; }
    public string? ContractTitle { get; set; }

    public Guid? ManagerId { get; set; }
    public string? ManagerName { get; set; }

    public int TotalTasks { get; set; }
    public int CompletedTasks { get; set; }

    public DateTime CreatedAt { get; set; }

    public string Version { get; set; } = string.Empty;
}
