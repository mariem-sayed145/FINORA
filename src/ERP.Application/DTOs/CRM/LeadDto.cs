namespace ERP.Application.DTOs.CRM;

public sealed class LeadDto
{
    public Guid Id { get; init; }

    public string FirstName { get; init; } = string.Empty;

    public string LastName { get; init; } = string.Empty;

    public string? CompanyName { get; init; }

    public string? Email { get; init; }

    public string? PhoneNumber { get; init; }

    public string? Source { get; init; }

    public string? Notes { get; init; }

    public string Status { get; init; } = string.Empty;

    public Guid? OwnerId { get; init; }

    public DateTime CreatedAt { get; init; }

    public string Version { get; init; } = string.Empty;
}