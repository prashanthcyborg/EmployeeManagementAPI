using EmployeeManagement.Application.DTOs.Auth;
using FluentValidation;

namespace EmployeeManagement.Application.Validators.Auth;

public class RegisterDtoValidator : AbstractValidator<RegisterDto>
{
    public RegisterDtoValidator()
    {
        RuleFor(x => x.Username).NotEmpty().MinimumLength(3).MaximumLength(50);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.Password).NotEmpty().MinimumLength(6).MaximumLength(100);
        RuleFor(x => x.Role).NotEmpty().Must(r => r is "Admin" or "User")
            .WithMessage("Role must be either 'Admin' or 'User'.");
    }
}
