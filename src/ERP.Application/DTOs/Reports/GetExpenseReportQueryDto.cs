namespace ERP.Application.DTOs.Reports;

public sealed class GetExpenseReportQueryDto
{
    public DateOnly? From { get; init; }
    public DateOnly? To { get; init; }
    public Guid? CategoryId { get; init; }
    public Guid? ContractId { get; init; }
    public Guid? AssignmentId { get; init; }
    public Guid? DepartmentId { get; init; }

    /// <summary>Category, Context (assignment, else contract) or Month. Empty means no breakdown.</summary>
    public string? GroupBy { get; init; }
}
