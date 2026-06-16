using EmployeeManagement.Application.DTOs.Employees;
using EmployeeManagement.Domain.Entities;

namespace EmployeeManagement.Application.Mappings;

/// <summary>Lightweight manual mapping between Employee entities and DTOs.</summary>
public static class EmployeeMappings
{
    public static EmployeeDto ToDto(this Employee e) => new()
    {
        Id = e.Id,
        FirstName = e.FirstName,
        LastName = e.LastName,
        Email = e.Email,
        PhoneNumber = e.PhoneNumber,
        JobTitle = e.JobTitle,
        Salary = e.Salary,
        DateOfJoining = e.DateOfJoining,
        IsActive = e.IsActive,
        DepartmentId = e.DepartmentId,
        DepartmentName = e.Department?.Name,
        CreatedAt = e.CreatedAt,
        UpdatedAt = e.UpdatedAt
    };

    public static Employee ToEntity(this CreateEmployeeDto dto) => new()
    {
        FirstName = dto.FirstName,
        LastName = dto.LastName,
        Email = dto.Email,
        PhoneNumber = dto.PhoneNumber,
        JobTitle = dto.JobTitle,
        Salary = dto.Salary,
        DateOfJoining = dto.DateOfJoining,
        DepartmentId = dto.DepartmentId,
        IsActive = true
    };

    public static void ApplyUpdate(this Employee e, UpdateEmployeeDto dto)
    {
        e.FirstName = dto.FirstName;
        e.LastName = dto.LastName;
        e.Email = dto.Email;
        e.PhoneNumber = dto.PhoneNumber;
        e.JobTitle = dto.JobTitle;
        e.Salary = dto.Salary;
        e.DateOfJoining = dto.DateOfJoining;
        e.IsActive = dto.IsActive;
        e.DepartmentId = dto.DepartmentId;
    }
}
