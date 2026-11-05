using ERP.Application.Common.Models;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.Operations.Timesheets;

namespace ERP.Application.Services.Interfaces.Operations;

public interface ITimeSheetServices
{
    Task<PaginatedList<TimesheetDto>> GetAllAsync(
        GetTimesheetsQueryDto query,
        CancellationToken ct = default);

    Task<GenericResult<TimesheetDto>> GetByIdAsync(
        Guid id,
        CancellationToken ct = default);

    Task<GenericResult<TimesheetDto>> CreateAsync(
        CreateTimesheetDto dto,
        Guid userId,
        CancellationToken ct = default);

    Task<GenericResult<TimesheetDto>> UpdateAsync(
        Guid id,
        UpdateTimesheetDto dto,
        Guid userId,
        CancellationToken ct = default);

    Task<GenericResult<TimesheetDto>> SubmitAsync(
        Guid id,
        Guid userId,
        CancellationToken ct = default);

    Task<GenericResult<TimesheetDto>> ApproveAsync(
        Guid id,
        Guid userId,
        CancellationToken ct = default);

    Task<GenericResult<TimesheetDto>> RejectAsync(
        Guid id,
        Guid userId,
        CancellationToken ct = default);
}