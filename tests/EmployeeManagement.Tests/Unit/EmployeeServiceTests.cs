using EmployeeManagement.Application.DTOs.Employees;
using EmployeeManagement.Application.Interfaces.Persistence;
using EmployeeManagement.Application.Services;
using EmployeeManagement.Application.Validators.Employees;
using EmployeeManagement.Domain.Entities;
using EmployeeManagement.Domain.Exceptions;
using FluentAssertions;
using Moq;
using Xunit;

namespace EmployeeManagement.Tests.Unit;

public class EmployeeServiceTests
{
    private readonly Mock<IEmployeeRepository> _repo = new();
    private readonly EmployeeService _sut;

    public EmployeeServiceTests()
    {
        // Use the real validators so validation behaviour is exercised end-to-end.
        _sut = new EmployeeService(
            _repo.Object,
            new CreateEmployeeDtoValidator(),
            new UpdateEmployeeDtoValidator());
    }

    private static CreateEmployeeDto ValidCreateDto() => new()
    {
        FirstName = "Jane",
        LastName = "Doe",
        Email = "jane@example.com",
        JobTitle = "Engineer",
        Salary = 90000,
        DateOfJoining = new DateTime(2024, 1, 1),
        DepartmentId = 1
    };

    [Fact]
    public async Task GetByIdAsync_WhenMissing_ThrowsNotFound()
    {
        _repo.Setup(r => r.GetByIdAsync(99, It.IsAny<CancellationToken>()))
             .ReturnsAsync((Employee?)null);

        var act = () => _sut.GetByIdAsync(99);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task GetByIdAsync_WhenFound_ReturnsDto()
    {
        _repo.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
             .ReturnsAsync(new Employee
             {
                 Id = 1, FirstName = "Jane", LastName = "Doe", Email = "jane@example.com",
                 DepartmentId = 1, Department = new Department { Id = 1, Name = "Engineering" }
             });

        var result = await _sut.GetByIdAsync(1);

        result.Id.Should().Be(1);
        result.DepartmentName.Should().Be("Engineering");
    }

    [Fact]
    public async Task CreateAsync_WithInvalidDto_ThrowsValidation()
    {
        var dto = ValidCreateDto();
        dto.Email = "not-an-email";
        dto.FirstName = "";

        var act = () => _sut.CreateAsync(dto);

        (await act.Should().ThrowAsync<ValidationException>())
            .Which.Errors.Should().ContainKeys(nameof(dto.Email), nameof(dto.FirstName));
    }

    [Fact]
    public async Task CreateAsync_WhenDepartmentMissing_ThrowsNotFound()
    {
        _repo.Setup(r => r.DepartmentExistsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(false);

        var act = () => _sut.CreateAsync(ValidCreateDto());

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task CreateAsync_WhenEmailExists_ThrowsConflict()
    {
        _repo.Setup(r => r.DepartmentExistsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _repo.Setup(r => r.EmailExistsAsync("jane@example.com", null, It.IsAny<CancellationToken>()))
             .ReturnsAsync(true);

        var act = () => _sut.CreateAsync(ValidCreateDto());

        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task CreateAsync_WhenValid_PersistsAndReturnsDto()
    {
        _repo.Setup(r => r.DepartmentExistsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _repo.Setup(r => r.EmailExistsAsync(It.IsAny<string>(), null, It.IsAny<CancellationToken>()))
             .ReturnsAsync(false);
        _repo.Setup(r => r.AddAsync(It.IsAny<Employee>(), It.IsAny<CancellationToken>()))
             .Callback<Employee, CancellationToken>((e, _) => e.Id = 42)
             .Returns(Task.CompletedTask);
        _repo.Setup(r => r.GetByIdAsync(42, It.IsAny<CancellationToken>()))
             .ReturnsAsync(new Employee
             {
                 Id = 42, FirstName = "Jane", LastName = "Doe", Email = "jane@example.com",
                 DepartmentId = 1, Department = new Department { Id = 1, Name = "Engineering" }
             });

        var result = await _sut.CreateAsync(ValidCreateDto());

        result.Id.Should().Be(42);
        _repo.Verify(r => r.AddAsync(It.IsAny<Employee>(), It.IsAny<CancellationToken>()), Times.Once);
        _repo.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_WhenMissing_ThrowsNotFound()
    {
        _repo.Setup(r => r.GetByIdAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync((Employee?)null);

        var act = () => _sut.DeleteAsync(5);

        await act.Should().ThrowAsync<NotFoundException>();
        _repo.Verify(r => r.Remove(It.IsAny<Employee>()), Times.Never);
    }

    [Fact]
    public async Task DeleteAsync_WhenFound_RemovesAndSaves()
    {
        var employee = new Employee { Id = 5 };
        _repo.Setup(r => r.GetByIdAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(employee);

        await _sut.DeleteAsync(5);

        _repo.Verify(r => r.Remove(employee), Times.Once);
        _repo.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
