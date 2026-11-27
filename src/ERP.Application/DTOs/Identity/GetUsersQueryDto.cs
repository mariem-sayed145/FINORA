namespace ERP.Application.DTOs.Identity;

public class GetUsersQueryDto
{
    public string? Search { get; set; }
    public string? Status { get; set; }
    public string? Role { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}