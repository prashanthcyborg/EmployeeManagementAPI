using EmployeeManagement.Application.DTOs.Employees;
using EmployeeManagement.Application.Interfaces.Persistence;
using EmployeeManagement.Application.Interfaces.Services;
using EmployeeManagement.Application.Mappings;
using EmployeeManagement.Domain.Exceptions;
using FluentValidation;
using ValidationException = EmployeeManagement.Domain.Exceptions.ValidationException;

namespace EmployeeManagement.Application.Services;

public class EmployeeService : IEmployeeService
{
    private readonly IEmployeeRepository _repository;
    private readonly IValidator<CreateEmployeeDto> _createValidator;
    private readonly IValidator<UpdateEmployeeDto> _updateValidator;

    public EmployeeService(
        IEmployeeRepository repository,
        IValidator<CreateEmployeeDto> createValidator,
        IValidator<UpdateEmployeeDto> updateValidator)
    {
        _repository = repository;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    public async Task<IReadOnlyList<EmployeeDto>> GetAllAsync(CancellationToken ct = default)
    {
        var employees = await _repository.GetAllAsync(ct);
        return employees.Select(e => e.ToDto()).ToList();
    }

    public async Task<EmployeeDto> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var employee = await _repository.GetByIdAsync(id, ct)
            ?? throw new NotFoundException(nameof(Domain.Entities.Employee), id);
        return employee.ToDto();
    }

    public async Task<EmployeeDto> CreateAsync(CreateEmployeeDto dto, CancellationToken ct = default)
    {
        await ValidateAsync(_createValidator, dto, ct);

        if (!await _repository.DepartmentExistsAsync(dto.DepartmentId, ct))
            throw new NotFoundException(nameof(Domain.Entities.Department), dto.DepartmentId);

        if (await _repository.EmailExistsAsync(dto.Email, null, ct))
            throw new ConflictException($"An employee with email '{dto.Email}' already exists.");

        var employee = dto.ToEntity();
        await _repository.AddAsync(employee, ct);
        await _repository.SaveChangesAsync(ct);

        // Re-fetch so the department navigation is populated for the response.
        var created = await _repository.GetByIdAsync(employee.Id, ct);
        return created!.ToDto();
    }

    public async Task<EmployeeDto> UpdateAsync(int id, UpdateEmployeeDto dto, CancellationToken ct = default)
    {
        await ValidateAsync(_updateValidator, dto, ct);

        var employee = await _repository.GetByIdAsync(id, ct)
            ?? throw new NotFoundException(nameof(Domain.Entities.Employee), id);

        if (!await _repository.DepartmentExistsAsync(dto.DepartmentId, ct))
            throw new NotFoundException(nameof(Domain.Entities.Department), dto.DepartmentId);

        if (await _repository.EmailExistsAsync(dto.Email, id, ct))
            throw new ConflictException($"An employee with email '{dto.Email}' already exists.");

        employee.ApplyUpdate(dto);
        _repository.Update(employee);
        await _repository.SaveChangesAsync(ct);

        var updated = await _repository.GetByIdAsync(id, ct);
        return updated!.ToDto();
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var employee = await _repository.GetByIdAsync(id, ct)
            ?? throw new NotFoundException(nameof(Domain.Entities.Employee), id);

        _repository.Remove(employee);
        await _repository.SaveChangesAsync(ct);
    }

    private static async Task ValidateAsync<T>(IValidator<T> validator, T instance, CancellationToken ct)
    {
        var result = await validator.ValidateAsync(instance, ct);
        if (result.IsValid) return;

        var errors = result.Errors
            .GroupBy(e => e.PropertyName)
            .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());

        throw new ValidationException(errors);
    }
}
