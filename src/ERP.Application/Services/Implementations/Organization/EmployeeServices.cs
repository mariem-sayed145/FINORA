using System.Linq.Expressions;
using ERP.Application.Abstractions.Identity;
using ERP.Application.Common.Errors;
using ERP.Application.Common.Models;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.Organization;
using ERP.Application.Repositories.Organization;
using ERP.Application.Services.Interfaces.Organization;
using ERP.Domain.Entities.Organization;

namespace ERP.Application.Services.Implementations.Organization;

public class EmployeeService : IEmployeeService
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IDepartmentRepository _departmentRepository;
    private readonly ICurrentUser _currentUser;

    public EmployeeService(
        IEmployeeRepository employeeRepository,
        IDepartmentRepository departmentRepository,
        ICurrentUser currentUser)
    {
        _employeeRepository = employeeRepository;
        _departmentRepository = departmentRepository;
        _currentUser = currentUser;
    }

    public async Task<PaginatedList<EmployeeDto>> GetAllAsync(
        GetEmployeesQueryDto query,
        CancellationToken cancellationToken = default)
    {
        var pageNumber = query.PageNumber < 1 ? 1 : query.PageNumber;
        var pageSize = query.PageSize < 1 ? 20 : Math.Min(query.PageSize, 100);

        Expression<Func<Employee, bool>> predicate = e =>
            !e.IsDeleted &&
            (string.IsNullOrEmpty(query.Search) ||
             e.FirstName.Contains(query.Search) ||
             e.LastName.Contains(query.Search) ||
             e.Email.Contains(query.Search) ||
             e.EmployeeNumber.Contains(query.Search)) &&
            (!query.DepartmentId.HasValue || e.DepartmentId == query.DepartmentId.Value) &&
            (!query.ManagerId.HasValue || e.ManagerId == query.ManagerId.Value) &&
            (!query.IsActive.HasValue || e.IsActive == query.IsActive.Value);

        var page = await _employeeRepository.GetAllAsync(
            pageNumber,
            pageSize,
            predicate,
            q => q.OrderBy(e => e.FirstName).ThenBy(e => e.LastName),
            cancellationToken);

        var items = page.Items.Select(Map).ToList();
        return new PaginatedList<EmployeeDto>(items, page.TotalCount, page.PageNumber, page.PageSize);
    }
    public async Task<GenericResult<EmployeeDto>> GetByIdAsync(
    Guid id, CancellationToken cancellationToken = default)
    {
        var employee = await _employeeRepository.GetByIdWithDetailsAsync(id, cancellationToken);
        if (employee is null)
            return GenericResult<EmployeeDto>.Failure("Employee not found");

        return GenericResult<EmployeeDto>.Success(Map(employee));
    }

    public async Task<GenericResult<EmployeeDto>> CreateAsync(
        CreateEmployeeRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.EmployeeNumber) ||
            string.IsNullOrWhiteSpace(request.FirstName) ||
            string.IsNullOrWhiteSpace(request.LastName) ||
            string.IsNullOrWhiteSpace(request.Email))
        {
            return GenericResult<EmployeeDto>.Failure(
                "EmployeeNumber, FirstName, LastName and Email are required");
        }

        var number = request.EmployeeNumber.Trim();
        var email = request.Email.Trim();

        if (await _employeeRepository.EmployeeNumberExistsAsync(number, null, cancellationToken))
            return GenericResult<EmployeeDto>.Failure("Employee number already exists");

        if (await _employeeRepository.EmailExistsAsync(email, null, cancellationToken))
            return GenericResult<EmployeeDto>.Failure("Email already exists");

        var dept = await _departmentRepository.GetByIdAsync(request.DepartmentId, cancellationToken);
        if (dept is null)
            return GenericResult<EmployeeDto>.Failure("Department not found");
        if (!dept.IsActive)
            return GenericResult<EmployeeDto>.Failure("Cannot assign employee to inactive department");

        if (request.ManagerId.HasValue)
        {
            var manager = await _employeeRepository.GetByIdAsync(request.ManagerId.Value, cancellationToken);
            if (manager is null || manager.IsDeleted || !manager.IsActive)
                return GenericResult<EmployeeDto>.Failure("Manager not found or inactive");
        }

        var employee = new Employee
        {
            Id = Guid.NewGuid(),
            EmployeeNumber = number,
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Email = email,
            PhoneNumber = request.PhoneNumber,
            JobTitle = request.JobTitle,
            HireDate = request.HireDate,
            DepartmentId = request.DepartmentId,
            ManagerId = request.ManagerId,
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow
        };

        await _employeeRepository.AddAsync(employee, cancellationToken);
        await _employeeRepository.SaveChangesAsync(cancellationToken);

        var created = await _employeeRepository.GetByIdWithDetailsAsync(employee.Id, cancellationToken);
        return GenericResult<EmployeeDto>.Success(Map(created!));
    }

    public async Task<GenericResult<EmployeeDto>> UpdateAsync(
        Guid id,
        UpdateEmployeeRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var employee = await _employeeRepository.GetByIdForUpdateAsync(id, cancellationToken);
        if (employee is null || employee.IsDeleted)
            return GenericResult<EmployeeDto>.Failure("Employee not found");

        if (!string.IsNullOrWhiteSpace(request.FirstName))
            employee.FirstName = request.FirstName.Trim();

        if (!string.IsNullOrWhiteSpace(request.LastName))
            employee.LastName = request.LastName.Trim();

        if (!string.IsNullOrWhiteSpace(request.Email))
        {
            var email = request.Email.Trim();
            if (await _employeeRepository.EmailExistsAsync(email, id, cancellationToken))
                return GenericResult<EmployeeDto>.Failure("Email already exists");
            employee.Email = email;
        }

        if (request.PhoneNumber is not null)
            employee.PhoneNumber = request.PhoneNumber;

        if (request.JobTitle is not null)
            employee.JobTitle = request.JobTitle;

        if (request.HireDate.HasValue)
            employee.HireDate = request.HireDate.Value;

        if (request.DepartmentId.HasValue)
        {
            var dept = await _departmentRepository.GetByIdAsync(request.DepartmentId.Value, cancellationToken);
            if (dept is null)
                return GenericResult<EmployeeDto>.Failure("Department not found");
            if (!dept.IsActive)
                return GenericResult<EmployeeDto>.Failure("Cannot assign employee to inactive department");

            employee.DepartmentId = request.DepartmentId.Value;
        }

        // مسح المدير: ابعتي ClearManager = true في DTO أو استخدمي property منفصلة
        if (request.ClearManager == true)
        {
            employee.ManagerId = null;
        }
        else if (request.ManagerId.HasValue)
        {
            if (request.ManagerId.Value == id)
                return GenericResult<EmployeeDto>.Failure("Employee cannot be their own manager");

            var manager = await _employeeRepository.GetByIdAsync(request.ManagerId.Value, cancellationToken);
            if (manager is null || manager.IsDeleted || !manager.IsActive)
                return GenericResult<EmployeeDto>.Failure("Manager not found or inactive");

            if (await _employeeRepository.WouldCreateManagerCycleAsync(id, request.ManagerId.Value, cancellationToken))
                return GenericResult<EmployeeDto>.Failure("This manager assignment would create a cycle");

            employee.ManagerId = request.ManagerId;
        }

        employee.UpdatedAt = DateTime.UtcNow;
        await _employeeRepository.SaveChangesAsync(cancellationToken);

        var updated = await _employeeRepository.GetByIdWithDetailsAsync(id, cancellationToken);
        return GenericResult<EmployeeDto>.Success(Map(updated!));
    }

    public async Task<Result> DeactivateAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var employee = await _employeeRepository.GetByIdForUpdateAsync(id, cancellationToken);
        if (employee is null || employee.IsDeleted)
            return Result.Failure("Employee not found");

        if (!employee.IsActive)
            return Result.Failure("Employee is already inactive");

        employee.IsActive = false;
        employee.UpdatedAt = DateTime.UtcNow;
        await _employeeRepository.SaveChangesAsync(cancellationToken);

        return Result.Success;
    }

    public async Task<Result> ActivateAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var employee = await _employeeRepository.GetByIdForUpdateAsync(id, cancellationToken);
        if (employee is null || employee.IsDeleted)
            return Result.Failure("Employee not found");

        if (employee.IsActive)
            return Result.Failure("Employee is already active");

        employee.IsActive = true;
        employee.UpdatedAt = DateTime.UtcNow;
        await _employeeRepository.SaveChangesAsync(cancellationToken);

        return Result.Success;
    }

    public async Task<GenericResult<PaginatedList<TaskSummaryDto>>> GetOpenTasksAsync(
        Guid employeeId, GetEmployeeOpenTasksQueryDto query, CancellationToken cancellationToken = default)
    {
        Guid? managerId = null;
        if (_currentUser is not { IsAuthenticated: true })
            return GenericResult<PaginatedList<TaskSummaryDto>>.Failure(EmployeeErrors.Forbidden);

        if (_currentUser.IsInRole(RoleConstants.Manager) && _currentUser.EmployeeId.HasValue)
            managerId = _currentUser.EmployeeId.Value;
        else if (!_currentUser.IsInRole(RoleConstants.HR))
            return GenericResult<PaginatedList<TaskSummaryDto>>.Failure(EmployeeErrors.Forbidden);

        var page = await _employeeRepository.GetOpenTasksAsync(
            employeeId, managerId, query.PageNumber, query.PageSize,
            query.SortBy, query.Descending, cancellationToken);
        if (page is null)
            return GenericResult<PaginatedList<TaskSummaryDto>>.Failure(EmployeeErrors.NotFound);

        var result = new PaginatedList<TaskSummaryDto>(page.Items.Select(row => new TaskSummaryDto
        {
            TaskId = row.TaskId,
            Title = row.Title,
            AssignmentId = row.AssignmentId,
            AssignmentName = row.AssignmentName,
            Status = row.Status.ToString(),
            Priority = row.Priority.ToString(),
            Deadline = row.DueAt.HasValue ? DateOnly.FromDateTime(row.DueAt.Value) : null
        }).ToList(), page.TotalCount, page.PageNumber, page.PageSize);

        return GenericResult<PaginatedList<TaskSummaryDto>>.Success(result);
    }

    private static EmployeeDto Map(Employee e) => new(
        e.Id,
        e.EmployeeNumber,
        e.FirstName,
        e.LastName,
        $"{e.FirstName} {e.LastName}".Trim(),
        e.Email,
        e.PhoneNumber,
        e.JobTitle,
        e.HireDate,
        e.DepartmentId,
        e.Department?.Name,
        e.ManagerId,
        e.Manager is null ? null : $"{e.Manager.FirstName} {e.Manager.LastName}",
        e.IsActive,
        e.CreatedAt);
}
