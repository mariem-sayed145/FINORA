namespace ERP.Application.DTOs.Notifications;

public sealed class GetNotificationsQueryDto
{
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 20;

    public bool? IsRead { get; set; }
    public string? Type { get; set; }
    public string? Priority { get; set; }

    public DateTime? CreatedFrom { get; set; }
    public DateTime? CreatedTo { get; set; }

    public string? SortBy { get; set; } = "createdAt";
    public bool Descending { get; set; } = true;
}