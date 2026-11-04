namespace ERP.Application.DTOs.Operations.Tasks;

public sealed class UpdateTaskStatusDto
{
    public string Status { get; set; } = string.Empty;
    public string? Comment { get; set; }
}