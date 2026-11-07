namespace ERP.Application.DTOs.Organization;

public class GetEmployeesQueryDto
{
    public string? Search { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? ManagerId { get; set; }
    public bool? IsActive { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}