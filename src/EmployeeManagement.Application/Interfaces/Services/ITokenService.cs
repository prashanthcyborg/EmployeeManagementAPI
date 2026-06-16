using EmployeeManagement.Domain.Entities;

namespace EmployeeManagement.Application.Interfaces.Services;

public interface ITokenService
{
    (string Token, DateTime ExpiresAt) CreateToken(User user);
}
