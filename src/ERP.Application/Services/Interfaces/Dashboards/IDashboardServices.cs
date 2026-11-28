using ERP.Application.Common.Results;
using ERP.Application.DTOs.Dashboards;

namespace ERP.Application.Services.Interfaces.Dashboards;

public interface IDashboardServices
{
    Task<GenericResult<ManagementDashboardDto>> GetManagementDashboardAsync(
        GetManagementDashboardQueryDto query,
        CancellationToken cancellationToken = default);

    Task<GenericResult<ManagerDashboardDto>> GetManagerDashboardAsync(
        GetManagerDashboardQueryDto query,
        CancellationToken cancellationToken = default);

    Task<GenericResult<EmployeeDashboardDto>> GetEmployeeDashboardAsync(
        GetEmployeeDashboardQueryDto query,
        CancellationToken cancellationToken = default);

    Task<GenericResult<FinanceDashboardDto>> GetFinanceDashboardAsync(
        GetFinanceDashboardQueryDto query,
        CancellationToken cancellationToken = default);
}
