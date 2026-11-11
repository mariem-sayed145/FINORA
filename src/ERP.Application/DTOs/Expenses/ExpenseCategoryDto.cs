namespace ERP.Application.DTOs.Expenses;

/// <summary>
/// Read model for an expense category (API endpoints E135–E139).
/// </summary>
/// <remarks>
/// Categories are managed reference data used to classify expenses
/// (SRS-FR-047, SRS-EXP-002). Deactivating a category never alters the
/// expenses already recorded against it.
/// </remarks>
public sealed class ExpenseCategoryDto
{
    /// <summary>Unique identifier of the category.</summary>
    public Guid Id { get; init; }

    /// <summary>Short unique code used to reference the category programmatically.</summary>
    public string Code { get; init; } = string.Empty;

    /// <summary>Human-readable name of the category.</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>Optional free-text description.</summary>
    public string? Description { get; init; }

    /// <summary>Whether the category may be selected on new expenses.</summary>
    public bool IsActive { get; init; }

    /// <summary>UTC creation timestamp.</summary>
    public DateTime CreatedAt { get; init; }

    /// <summary>Opaque optimistic-concurrency token echoed back on updates.</summary>
    public string Version { get; init; } = string.Empty;
}
