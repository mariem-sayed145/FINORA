namespace ERP.Application.DTOs.Services;

public sealed class ContractChangeDto
{
    public DateTime OccurredAt { get; set; }
    public Guid? UserId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string? OldValues { get; set; }
    public string? NewValues { get; set; }
}
