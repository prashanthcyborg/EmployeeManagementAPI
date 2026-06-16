using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using EmployeeManagement.Application.DTOs.Auth;
using EmployeeManagement.Application.DTOs.Employees;
using FluentAssertions;
using Xunit;

namespace EmployeeManagement.Tests.Integration;

public class EmployeesEndpointTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public EmployeesEndpointTests(CustomWebApplicationFactory factory) => _factory = factory;

    private static CreateEmployeeDto NewEmployee(string email) => new()
    {
        FirstName = "Jane",
        LastName = "Doe",
        Email = email,
        JobTitle = "Engineer",
        Salary = 90000,
        DateOfJoining = new DateTime(2024, 1, 1),
        DepartmentId = 1 // seeded "Engineering"
    };

    private async Task<HttpClient> CreateAuthenticatedClientAsync(string suffix, string role = "Admin")
    {
        var client = _factory.CreateClient();
        var register = new RegisterDto
        {
            Username = $"user-{suffix}",
            Email = $"user-{suffix}@test.com",
            Password = "Passw0rd!",
            Role = role
        };
        var response = await client.PostAsJsonAsync("/api/auth/register", register);
        response.EnsureSuccessStatusCode();

        var auth = await response.Content.ReadFromJsonAsync<AuthResponseDto>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.Token);
        return client;
    }

    [Fact]
    public async Task Register_ReturnsToken()
    {
        var client = _factory.CreateClient();
        var dto = new RegisterDto { Username = "reg-test", Email = "reg-test@test.com", Password = "Passw0rd!", Role = "User" };

        var response = await client.PostAsJsonAsync("/api/auth/register", dto);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var auth = await response.Content.ReadFromJsonAsync<AuthResponseDto>();
        auth!.Token.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task GetEmployees_WithoutToken_Returns401()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/employees");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task CreateThenGet_RoundTrips()
    {
        var client = await CreateAuthenticatedClientAsync("crud");

        var create = await client.PostAsJsonAsync("/api/employees", NewEmployee("crud@test.com"));
        create.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = await create.Content.ReadFromJsonAsync<EmployeeDto>();
        created!.Id.Should().BeGreaterThan(0);
        created.DepartmentName.Should().Be("Engineering");

        var get = await client.GetAsync($"/api/employees/{created.Id}");
        get.StatusCode.Should().Be(HttpStatusCode.OK);
        var fetched = await get.Content.ReadFromJsonAsync<EmployeeDto>();
        fetched!.Email.Should().Be("crud@test.com");
    }

    [Fact]
    public async Task Create_WithInvalidPayload_Returns400()
    {
        var client = await CreateAuthenticatedClientAsync("invalid");
        var dto = NewEmployee("not-an-email");
        dto.Email = "not-an-email";
        dto.FirstName = "";

        var response = await client.PostAsJsonAsync("/api/employees", dto);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Create_WithMissingDepartment_Returns404()
    {
        var client = await CreateAuthenticatedClientAsync("nodept");
        var dto = NewEmployee("nodept@test.com");
        dto.DepartmentId = 999;

        var response = await client.PostAsJsonAsync("/api/employees", dto);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetById_WhenMissing_Returns404()
    {
        var client = await CreateAuthenticatedClientAsync("missing");

        var response = await client.GetAsync("/api/employees/424242");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Delete_AsNonAdmin_Returns403()
    {
        var client = await CreateAuthenticatedClientAsync("user-role", role: "User");

        var create = await client.PostAsJsonAsync("/api/employees", NewEmployee("deletable@test.com"));
        var created = await create.Content.ReadFromJsonAsync<EmployeeDto>();

        var response = await client.DeleteAsync($"/api/employees/{created!.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Delete_AsAdmin_Returns204()
    {
        var client = await CreateAuthenticatedClientAsync("admin-del");

        var create = await client.PostAsJsonAsync("/api/employees", NewEmployee("admindel@test.com"));
        var created = await create.Content.ReadFromJsonAsync<EmployeeDto>();

        var response = await client.DeleteAsync($"/api/employees/{created!.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }
}
