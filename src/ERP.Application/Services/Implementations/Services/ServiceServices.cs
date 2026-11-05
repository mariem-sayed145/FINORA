using System.Linq.Expressions;
using AutoMapper;
using ERP.Application.Common.Errors;
using ERP.Application.Common.Exceptions;
using ERP.Application.Common.Models;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.Services;
using ERP.Application.Repositories.Services;
using ERP.Application.Services.Interfaces.Services;
using ERP.Domain.Entities.Services;
using Microsoft.EntityFrameworkCore;

namespace ERP.Application.Services.Implementations.Services;

public sealed class ServiceServices : IServiceServices
{
    private readonly IServiceRepository _repository;
    private readonly IMapper _mapper;

    public ServiceServices(IServiceRepository repository, IMapper mapper)
    {
        _repository = repository;
        _mapper = mapper;
    }

    public async Task<PaginatedList<ServiceDto>> GetAllAsync(
        GetServicesQueryDto query,
        CancellationToken cancellationToken = default)
    {
        var services = await _repository.GetAllAsync(
            query.PageNumber,
            query.PageSize,
            BuildPredicate(query),
            items => ApplySorting(items, query.SortBy, query.Descending),
            cancellationToken);

        return new PaginatedList<ServiceDto>(
            _mapper.Map<IReadOnlyList<ServiceDto>>(services.Items),
            services.TotalCount,
            services.PageNumber,
            services.PageSize);
    }

    public async Task<GenericResult<ServiceDto>> CreateAsync(
        CreateServiceDto dto,
        CancellationToken cancellationToken = default)
    {
        var code = dto.Code.Trim().ToUpperInvariant();
        var name = dto.Name.Trim();
        var normalizedName = name.ToUpperInvariant();

        var duplicateError = await FindDuplicateErrorAsync(
            code, normalizedName, null, cancellationToken);
        if (duplicateError is not null)
            return Failure(duplicateError);

        var service = _mapper.Map<Service>(dto);
        service.Code = code;
        service.Name = name;
        service.Category = NormalizeOptionalText(dto.Category);
        service.Description = NormalizeOptionalText(dto.Description);
        service.IsActive = true;

        try
        {
            await _repository.AddAsync(service, cancellationToken);
            await _repository.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            duplicateError = await FindDuplicateErrorAsync(
                code, normalizedName, null, cancellationToken);
            if (duplicateError is not null)
                return Failure(duplicateError);

            throw;
        }

        return Success(service);
    }

    public async Task<GenericResult<ServiceDto>> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var service = await _repository.GetByIdAsync(id, cancellationToken);
        return service is null
            ? Failure(ServiceErrors.NotFound)
            : Success(service);
    }

    public async Task<GenericResult<ServiceDto>> UpdateAsync(
        Guid id,
        UpdateServiceDto dto,
        CancellationToken cancellationToken = default)
    {
        var service = await _repository.GetByIdForUpdateAsync(id, cancellationToken);
        if (service is null)
            return Failure(ServiceErrors.NotFound);

        if (!TryDecodeVersion(dto.Version, out var requestedVersion))
            return Failure(ServiceErrors.InvalidVersion);
        if (!service.RowVersion.SequenceEqual(requestedVersion))
            return Failure(ServiceErrors.VersionConflict);

        var code = dto.Code.Trim().ToUpperInvariant();
        var name = dto.Name.Trim();
        var normalizedName = name.ToUpperInvariant();
        var duplicateError = await FindDuplicateErrorAsync(
            code, normalizedName, id, cancellationToken);
        if (duplicateError is not null)
            return Failure(duplicateError);

        _mapper.Map(dto, service);
        service.Code = code;
        service.Name = name;
        service.Category = NormalizeOptionalText(dto.Category);
        service.Description = NormalizeOptionalText(dto.Description);
        _repository.SetOriginalRowVersion(service, requestedVersion);

        try
        {
            await _repository.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            return Failure(ServiceErrors.VersionConflict);
        }
        catch (DbUpdateException)
        {
            duplicateError = await FindDuplicateErrorAsync(
                code, normalizedName, id, cancellationToken);
            if (duplicateError is not null)
                return Failure(duplicateError);

            throw;
        }

        return Success(service);
    }

    public Task<GenericResult<ServiceDto>> ActivateAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        SetActiveAsync(id, true, cancellationToken);

    public Task<GenericResult<ServiceDto>> DeactivateAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        SetActiveAsync(id, false, cancellationToken);

    private async Task<GenericResult<ServiceDto>> SetActiveAsync(
        Guid id,
        bool isActive,
        CancellationToken cancellationToken)
    {
        var service = await _repository.GetByIdForUpdateAsync(
            id,
            cancellationToken);

        if (service is null)
            return Failure(ServiceErrors.NotFound);

        if (service.IsActive == isActive)
            return Success(service);

        service.IsActive = isActive;

        try
        {
            await _repository.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            var currentService = await _repository.GetByIdAsync(
                id,
                cancellationToken);

            if (currentService is not null && currentService.IsActive == isActive)
                return Success(currentService);

            return Failure(ServiceErrors.VersionConflict);
        }

        return Success(service);
    }

    private async Task<string?> FindDuplicateErrorAsync(
        string code,
        string normalizedName,
        Guid? excludedId,
        CancellationToken cancellationToken)
    {
        if (await _repository.FindAsync(
                service => service.Id != excludedId && service.Code.ToUpper() == code,
                cancellationToken) is not null)
            return ServiceErrors.DuplicateCode;

        if (await _repository.FindAsync(
                service => service.Id != excludedId &&
                           service.Name.ToUpper() == normalizedName,
                cancellationToken) is not null)
            return ServiceErrors.DuplicateName;

        return null;
    }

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

    private GenericResult<ServiceDto> Success(Service service) =>
        GenericResult<ServiceDto>.Success(_mapper.Map<ServiceDto>(service));

    private static GenericResult<ServiceDto> Failure(string error) =>
        GenericResult<ServiceDto>.Failure(error);

    private static Expression<Func<Service, bool>> BuildPredicate(
        GetServicesQueryDto query)
    {
        var category = string.IsNullOrWhiteSpace(query.Category)
            ? null
            : query.Category.Trim();

        var status = query.Status?.Trim().ToLowerInvariant();

        var search = string.IsNullOrWhiteSpace(query.Search)
            ? null
            : query.Search.Trim();

        return service =>
            (category == null || service.Category == category) &&
            (status == null ||
             (status == "active" && service.IsActive) ||
             (status == "inactive" && !service.IsActive)) &&
            (search == null ||
             service.Name.Contains(search) ||
             service.Code.Contains(search));
    }

    private static IOrderedQueryable<Service> ApplySorting(
        IQueryable<Service> services,
        string? sortBy,
        bool descending)
    {
        return (sortBy?.Trim().ToLowerInvariant(), descending) switch
        {
            ("code", false) =>
                services.OrderBy(service => service.Code)
                    .ThenBy(service => service.Id),

            ("code", true) =>
                services.OrderByDescending(service => service.Code)
                    .ThenByDescending(service => service.Id),

            ("name", true) =>
                services.OrderByDescending(service => service.Name)
                    .ThenByDescending(service => service.Id),

            _ =>
                services.OrderBy(service => service.Name)
                    .ThenBy(service => service.Id)
        };
    }

    private static string? NormalizeOptionalText(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
