namespace ERP.Application.DTOs.Operations;

public sealed class CreateAssignmentDto
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    public DateOnly? StartDate { get; set; }
    public DateOnly? DueDate { get; set; }

    public Guid ContractId { get; set; }
    public Guid ContractServiceId { get; set; }
    public Guid? ManagerId { get; set; }
}
