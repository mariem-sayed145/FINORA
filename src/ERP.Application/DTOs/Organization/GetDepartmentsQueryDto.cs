namespace ERP.Application.DTOs.Organization;

public class GetDepartmentsQueryDto
{
    public string? Search { get; set; }
    public bool? IsActive { get; set; }
    public Guid? ParentDepartmentId { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}