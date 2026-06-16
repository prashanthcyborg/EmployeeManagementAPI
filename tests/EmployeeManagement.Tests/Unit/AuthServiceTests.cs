using EmployeeManagement.Application.DTOs.Auth;
using EmployeeManagement.Application.Interfaces.Persistence;
using EmployeeManagement.Application.Interfaces.Services;
using EmployeeManagement.Application.Services;
using EmployeeManagement.Application.Validators.Auth;
using EmployeeManagement.Domain.Entities;
using EmployeeManagement.Domain.Exceptions;
using FluentAssertions;
using Moq;
using Xunit;

namespace EmployeeManagement.Tests.Unit;

public class AuthServiceTests
{
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<IPasswordHasher> _hasher = new();
    private readonly Mock<ITokenService> _tokens = new();
    private readonly AuthService _sut;

    public AuthServiceTests()
    {
        _sut = new AuthService(
            _users.Object,
            _hasher.Object,
            _tokens.Object,
            new RegisterDtoValidator(),
            new LoginDtoValidator());
    }

    [Fact]
    public async Task RegisterAsync_WithInvalidDto_ThrowsValidation()
    {
        var dto = new RegisterDto { Username = "ab", Email = "bad", Password = "123", Role = "Boss" };

        var act = () => _sut.RegisterAsync(dto);

        await act.Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task RegisterAsync_WhenUserExists_ThrowsConflict()
    {
        _users.Setup(u => u.ExistsAsync("admin", "admin@test.com", It.IsAny<CancellationToken>()))
              .ReturnsAsync(true);

        var dto = new RegisterDto { Username = "admin", Email = "admin@test.com", Password = "Passw0rd!", Role = "Admin" };
        var act = () => _sut.RegisterAsync(dto);

        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task RegisterAsync_WhenValid_HashesPasswordAndReturnsToken()
    {
        _users.Setup(u => u.ExistsAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
              .ReturnsAsync(false);
        _hasher.Setup(h => h.Hash("Passw0rd!")).Returns("hashed");
        _tokens.Setup(t => t.CreateToken(It.IsAny<User>()))
               .Returns(("jwt-token", new DateTime(2030, 1, 1)));

        var dto = new RegisterDto { Username = "admin", Email = "admin@test.com", Password = "Passw0rd!", Role = "Admin" };
        var result = await _sut.RegisterAsync(dto);

        result.Token.Should().Be("jwt-token");
        result.Role.Should().Be("Admin");
        _users.Verify(u => u.AddAsync(It.Is<User>(x => x.PasswordHash == "hashed"), It.IsAny<CancellationToken>()), Times.Once);
        _users.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task LoginAsync_WhenUserNotFound_ThrowsUnauthorized()
    {
        _users.Setup(u => u.GetByUsernameAsync("ghost", It.IsAny<CancellationToken>()))
              .ReturnsAsync((User?)null);

        var act = () => _sut.LoginAsync(new LoginDto { Username = "ghost", Password = "x" });

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task LoginAsync_WhenPasswordWrong_ThrowsUnauthorized()
    {
        _users.Setup(u => u.GetByUsernameAsync("admin", It.IsAny<CancellationToken>()))
              .ReturnsAsync(new User { Username = "admin", PasswordHash = "hashed" });
        _hasher.Setup(h => h.Verify("wrong", "hashed")).Returns(false);

        var act = () => _sut.LoginAsync(new LoginDto { Username = "admin", Password = "wrong" });

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task LoginAsync_WhenValid_ReturnsToken()
    {
        _users.Setup(u => u.GetByUsernameAsync("admin", It.IsAny<CancellationToken>()))
              .ReturnsAsync(new User { Id = 1, Username = "admin", Email = "admin@test.com", Role = "Admin", PasswordHash = "hashed" });
        _hasher.Setup(h => h.Verify("Passw0rd!", "hashed")).Returns(true);
        _tokens.Setup(t => t.CreateToken(It.IsAny<User>()))
               .Returns(("jwt-token", new DateTime(2030, 1, 1)));

        var result = await _sut.LoginAsync(new LoginDto { Username = "admin", Password = "Passw0rd!" });

        result.Token.Should().Be("jwt-token");
        result.Username.Should().Be("admin");
    }
}
