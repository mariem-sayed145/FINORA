using ERP.Application.Common.Models;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.Operations;

namespace ERP.Application.Services.Interfaces.Operations;

public interface IAssignmentServices
{
    Task<PaginatedList<AssignmentDto>> GetAllAsync(
        GetAssignmentsQueryDto query,
        CancellationToken cancellationToken = default);

    Task<GenericResult<AssignmentDto>> CreateAsync(
        CreateAssignmentDto dto,
        CancellationToken cancellationToken = default);

    Task<GenericResult<AssignmentDto>> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<GenericResult<AssignmentDto>> AssignManagerAsync(
        Guid id,
        AssignManagerDto dto,
        CancellationToken cancellationToken = default);

    Task<GenericResult<AssignmentDto>> HoldAsync(
        Guid id,
        string version,
        CancellationToken cancellationToken = default);

    Task<GenericResult<AssignmentDto>> ResumeAsync(
        Guid id,
        string version,
        CancellationToken cancellationToken = default);

    Task<GenericResult<AssignmentDto>> CancelAsync(
        Guid id,
        string version,
        CancellationToken cancellationToken = default);

    Task<GenericResult<AssignmentDto>> CompleteAsync(
        Guid id,
        string version,
        CancellationToken cancellationToken = default);

    Task<GenericResult<AssignmentProgressDto>> GetProgressAsync(
        Guid id,
        CancellationToken cancellationToken = default);
}