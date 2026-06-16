using EmployeeManagement.Domain.Common;

namespace EmployeeManagement.Domain.Entities;

public class Employee : BaseEntity
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string JobTitle { get; set; } = string.Empty;
    public decimal Salary { get; set; }
    public DateTime DateOfJoining { get; set; }
    public bool IsActive { get; set; } = true;

    // Foreign key
    public int DepartmentId { get; set; }
    public Department? Department { get; set; }
}
