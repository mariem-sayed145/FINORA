using AutoMapper;
using ERP.Application.Common.Errors;
using ERP.Application.Common.Exceptions;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.Services;
using ERP.Application.Repositories.Services;
using ERP.Application.Repositories.Audit;
using ERP.Application.Repositories.Operations;
using ERP.Application.Services.Interfaces.Services;
using ERP.Domain.Entities.Services;
using ERP.Domain.Enums;
using ERP.Domain.Entities.Audit;
using Microsoft.EntityFrameworkCore;

namespace ERP.Application.Services.Implementations.Services;

public sealed class ServiceContractServices : IServiceContractServices
{
    private readonly IContractRepository _contractRepository;
    private readonly IServiceContractRepository _repository;
    private readonly IServiceRepository _serviceRepository;
    private readonly IAssignmentRepository _assignmentRepository;
    private readonly IAuditLogRepository _auditLogRepository;
    private readonly IMapper _mapper;

    public ServiceContractServices(
        IContractRepository contractRepository,
        IServiceContractRepository repository,
        IServiceRepository serviceRepository,
        IAssignmentRepository assignmentRepository,
        IAuditLogRepository auditLogRepository,
        IMapper mapper)
    {
        _contractRepository = contractRepository;
        _repository = repository;
        _serviceRepository = serviceRepository;
        _assignmentRepository = assignmentRepository;
        _auditLogRepository = auditLogRepository;
        _mapper = mapper;
    }

    public async Task<GenericResult<IReadOnlyList<ContractedServiceDto>>> GetAllAsync(
        Guid contractId,
        CancellationToken cancellationToken = default)
    {
        if (await _contractRepository.GetByIdAsync(contractId, cancellationToken) is null)
            return FailureList(ContractErrors.NotFound);

        var items = await _repository.GetByContractIdAsync(contractId, cancellationToken);
        return GenericResult<IReadOnlyList<ContractedServiceDto>>.Success(
            _mapper.Map<IReadOnlyList<ContractedServiceDto>>(items));
    }

    public async Task<GenericResult<ContractedServiceDto>> CreateAsync(
        Guid contractId,
        CreateContractedServiceDto dto,
        CancellationToken cancellationToken = default)
    {
        var contract = await _contractRepository.GetByIdAsync(contractId, cancellationToken);
        if (contract is null)
            return Failure(ContractErrors.NotFound);
        if (contract.Status != ContractStatus.Draft)
            return Failure(ContractErrors.InvalidTransition);
        if (dto.ServiceId == Guid.Empty)
            return Failure(ContractErrors.ServiceNotFound);
        if (dto.Price.HasValue && dto.Price.Value < 0)
            return Failure(ContractErrors.InvalidContractedServicePrice);

        var service = await _serviceRepository.GetByIdAsync(dto.ServiceId, cancellationToken);
        if (service is null)
            return Failure(ContractErrors.ServiceNotFound);
        if (!service.IsActive)
            return Failure(ContractErrors.ServiceInactive);
        if (await _repository.ExistsForContractAsync(
                contractId, dto.ServiceId, cancellationToken: cancellationToken))
            return Failure(ContractErrors.ContractedServiceAlreadyExists);

        var contractedService = new ContractService
        {
            ContractId = contractId,
            ServiceId = dto.ServiceId,
            Description = NormalizeOptionalText(dto.Description),
            AgreedPrice = dto.Price,
            BillingBasis = NormalizeOptionalText(dto.BillingBasis)
        };

        await _repository.AddAsync(contractedService, cancellationToken);
        try
        {
            await _repository.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            if (await _repository.ExistsForContractAsync(
                    contractId, dto.ServiceId, cancellationToken: cancellationToken))
                return Failure(ContractErrors.ContractedServiceAlreadyExists);
            throw;
        }

        var saved = await _repository.GetByIdAndContractAsync(
            contractId, contractedService.Id, cancellationToken: cancellationToken);
        return saved is null
            ? Failure(ContractErrors.ContractedServiceNotFound)
            : Success(saved);
    }

    public async Task<GenericResult<ContractedServiceDto>> GetByIdAsync(
        Guid contractId,
        Guid contractedServiceId,
        CancellationToken cancellationToken = default)
    {
        if (await _contractRepository.GetByIdAsync(contractId, cancellationToken) is null)
            return Failure(ContractErrors.NotFound);

        var item = await _repository.GetByIdAndContractAsync(
            contractId, contractedServiceId, cancellationToken: cancellationToken);
        return item is null
            ? Failure(ContractErrors.ContractedServiceNotFound)
            : Success(item);
    }

    public async Task<GenericResult<ContractedServiceDto>> UpdateAsync(
        Guid contractId,
        Guid contractedServiceId,
        UpdateContractedServiceDto dto,
        CancellationToken cancellationToken = default)
    {
        var contract = await _contractRepository.GetByIdAsync(contractId, cancellationToken);
        if (contract is null)
            return Failure(ContractErrors.NotFound);
        if (contract.Status != ContractStatus.Draft)
            return Failure(ContractErrors.InvalidTransition);

        if (dto.Price.HasValue && dto.Price.Value < 0)
            return Failure(ContractErrors.InvalidContractedServicePrice);

        var item = await _repository.GetByIdAndContractAsync(
            contractId, contractedServiceId, tracked: true,
            cancellationToken: cancellationToken);
        if (item is null)
            return Failure(ContractErrors.ContractedServiceNotFound);

        if (!TryDecodeVersion(dto.Version, out var requestedVersion))
            return Failure(ContractErrors.InvalidVersion);
        if (!item.RowVersion.SequenceEqual(requestedVersion))
            return Failure(ContractErrors.VersionConflict);

        item.Description = NormalizeOptionalText(dto.Description);
        item.AgreedPrice = dto.Price;
        item.BillingBasis = NormalizeOptionalText(dto.BillingBasis);
        _repository.SetOriginalRowVersion(item, requestedVersion);

        try
        {
            await _repository.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            return Failure(ContractErrors.VersionConflict);
        }

        var updated = await _repository.GetByIdAndContractAsync(
            contractId, contractedServiceId, cancellationToken: cancellationToken);
        return updated is null
            ? Failure(ContractErrors.ContractedServiceNotFound)
            : Success(updated);
    }

    public async Task<GenericResult<bool>> DeleteAsync(
        Guid contractId,
        Guid contractedServiceId,
        CancellationToken cancellationToken = default)
    {
        var contract = await _contractRepository.GetByIdAsync(contractId, cancellationToken);
        if (contract is null)
            return GenericResult<bool>.Failure(ContractErrors.NotFound);
        if (contract.Status != ContractStatus.Draft)
            return GenericResult<bool>.Failure(ContractErrors.InvalidTransition);

        var item = await _repository.GetByIdAndContractAsync(
            contractId, contractedServiceId, tracked: true,
            cancellationToken: cancellationToken);
        if (item is null)
            return GenericResult<bool>.Failure(ContractErrors.ContractedServiceNotFound);

        _repository.Remove(item);
        await _repository.SaveChangesAsync(cancellationToken);
        return GenericResult<bool>.Success(true);
    }

    public async Task<GenericResult<ContractedServiceDto>> CancelAsync(
        Guid contractId,
        Guid contractedServiceId,
        CancelContractedServiceDto request,
        CancellationToken cancellationToken = default)
    {
        var reason = request.Reason?.Trim();
        if (string.IsNullOrWhiteSpace(reason))
            return Failure(ContractErrors.CancellationReasonRequired);

        var contract = await _contractRepository.GetByIdAsync(contractId, cancellationToken);
        if (contract is null)
            return Failure(ContractErrors.NotFound);

        var item = await _repository.GetByIdAndContractAsync(
            contractId, contractedServiceId, tracked: true,
            cancellationToken: cancellationToken);
        if (item is null)
            return Failure(ContractErrors.ContractedServiceNotFound);

        if (item.Status is not ContractedServiceStatus.Pending and not ContractedServiceStatus.InProgress)
            return Failure(ContractErrors.InvalidTransition);

        if (!TryDecodeVersion(request.Version, out var requestedVersion))
            return Failure(ContractErrors.InvalidVersion);
        if (!item.RowVersion.SequenceEqual(requestedVersion))
            return Failure(ContractErrors.VersionConflict);

        if (await _assignmentRepository.HasOpenAssignmentsForContractServiceAsync(
                contractId, contractedServiceId, cancellationToken))
            return Failure(ContractErrors.OpenAssignmentsExist);

        var oldStatus = item.Status;
        item.Status = ContractedServiceStatus.Cancelled;
        _repository.SetOriginalRowVersion(item, requestedVersion);
        await _auditLogRepository.AddAsync(new AuditLog
        {
            Action = "ContractedServiceCancelled",
            EntityType = nameof(ContractService),
            EntityId = item.Id.ToString(),
            OldValues = System.Text.Json.JsonSerializer.Serialize(new { Status = oldStatus }),
            NewValues = System.Text.Json.JsonSerializer.Serialize(new { Status = item.Status, Reason = reason }),
            OccurredAt = DateTime.UtcNow
        }, cancellationToken);

        try
        {
            await _repository.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            return Failure(ContractErrors.VersionConflict);
        }

        var updated = await _repository.GetByIdAndContractAsync(
            contractId, contractedServiceId, cancellationToken: cancellationToken);
        return updated is null
            ? Failure(ContractErrors.ContractedServiceNotFound)
            : Success(updated);
    }

    private static string? NormalizeOptionalText(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static bool TryDecodeVersion(string? version, out byte[] rowVersion)
    {
        rowVersion = [];
        if (string.IsNullOrWhiteSpace(version))
            return false;

        try
        {
            rowVersion = Convert.FromBase64String(version);
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private GenericResult<ContractedServiceDto> Success(ContractService item) =>
        GenericResult<ContractedServiceDto>.Success(
            _mapper.Map<ContractedServiceDto>(item));

    private static GenericResult<ContractedServiceDto> Failure(string error) =>
        GenericResult<ContractedServiceDto>.Failure(error);

    private static GenericResult<IReadOnlyList<ContractedServiceDto>> FailureList(string error) =>
        GenericResult<IReadOnlyList<ContractedServiceDto>>.Failure(error);
}
