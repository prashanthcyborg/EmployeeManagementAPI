using EmployeeManagement.Domain.Common;

namespace EmployeeManagement.Domain.Entities;

/// <summary>
/// Application user used for JWT authentication. Passwords are stored as
/// BCrypt hashes, never in plain text.
/// </summary>
public class User : BaseEntity
{
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Role { get; set; } = "User";
}
