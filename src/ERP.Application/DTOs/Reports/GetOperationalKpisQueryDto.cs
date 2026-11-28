namespace ERP.Application.DTOs.Reports;

public sealed class GetOperationalKpisQueryDto
{
    public DateOnly? From { get; init; }
    public DateOnly? To { get; init; }

    /// <summary>Only the assignments managed by this employee (and their tasks).</summary>
    public Guid? ManagerId { get; init; }

    /// <summary>Only the tasks assigned to this employee.</summary>
    public Guid? EmployeeId { get; init; }
}
