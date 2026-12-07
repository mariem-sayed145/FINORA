namespace ERP.Application.Abstractions.Identity;


public static class RoleConstants
{
    public const string Admin = "Admin";
    public const string Management = "Management";
    public const string Finance = "Finance";
    public const string HR = "HR";
    public const string Sales = "Sales";
    public const string Manager = "Manager";
    public const string Employee = "Employee";

    public static readonly IReadOnlyList<string> All =
    [
        Admin,
        Management,
        Finance,
        HR,
        Sales,
        Manager,
        Employee
    ];
}
