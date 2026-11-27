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
}
