using ERP.Application.Common.Results;
using ERP.Application.DTOs.Accounting;
using ERP.Application.DTOs.Reports;

namespace ERP.Application.Services.Interfaces.Reports;

public interface IReportServices
{
    Task<GenericResult<RevenueReportDto>> GetRevenueReportAsync(
        GetRevenueReportQueryDto query, CancellationToken cancellationToken = default);

    Task<GenericResult<ExpenseReportDto>> GetExpenseReportAsync(
        GetExpenseReportQueryDto query, CancellationToken cancellationToken = default);

    Task<GenericResult<AccountsReceivableDto>> GetAccountsReceivableAsync(
        GetAccountsReceivableQueryDto query, CancellationToken cancellationToken = default);

    Task<GenericResult<OperationalKpisReportDto>> GetOperationalKpisAsync(
        GetOperationalKpisQueryDto query, CancellationToken cancellationToken = default);

    Task<GenericResult<ProfitAndLossDto>> GetProfitAndLossAsync(
        GetProfitAndLossQueryDto query, CancellationToken cancellationToken = default);

    Task<GenericResult<CashFlowReportDto>> GetCashFlowAsync(
        GetCashFlowQueryDto query, CancellationToken cancellationToken = default);

    Task<GenericResult<TrialBalanceDto>> GetTrialBalanceAsync(
        GetTrialBalanceQueryDto query, CancellationToken cancellationToken = default);

    Task<GenericResult<FinancialKpisDto>> GetFinancialKpisAsync(
        GetFinancialKpisQueryDto query, CancellationToken cancellationToken = default);

    /// <summary>Gets a manager-scoped employee performance summary.</summary>
    /// <param name="employeeId">Employee whose team performance is requested.</param>
    /// <param name="from">Optional inclusive starting date; defaults to the start of the current year.</param>
    /// <param name="to">Optional inclusive ending date; defaults to today.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    /// <returns>Performance metrics or an authorization, period, or not-found error.</returns>
    Task<GenericResult<EmployeePerformanceDto>> GetEmployeePerformanceAsync(
        Guid employeeId, DateOnly? from, DateOnly? to, CancellationToken cancellationToken = default);
}
