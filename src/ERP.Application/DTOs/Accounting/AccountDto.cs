namespace ERP.Application.DTOs.Accounting;

public sealed class AccountDto
{
    public Guid Id { get; init; }
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;

    /// <summary>Asset, Liability, Equity, Revenue or Expense.</summary>
    public string Type { get; init; } = string.Empty;

    public string? Description { get; init; }
    public Guid? ParentId { get; init; }
    public bool IsActive { get; init; }

    /// <summary>Concurrency token. Send it back unchanged on PUT, activate and deactivate.</summary>
    public string Version { get; init; } = string.Empty;
}
