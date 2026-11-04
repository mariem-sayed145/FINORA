namespace ERP.Application.DTOs.Operations;

public sealed class AssignManagerDto
{
    public Guid ManagerId { get; set; }
    public string Version { get; set; } = string.Empty;
}