# Employee Management API

A RESTful Employee Management API built with **.NET 9**, following **Clean Architecture**.

## Features

- **CRUD** operations for employees
- **SQL Server** database via **Entity Framework Core 9** (code-first migrations)
- **Clean Architecture** — Domain / Application / Infrastructure / API layers
- **DTOs** for all request/response models (entities never leave the API boundary)
- **JWT Authentication** with role-based authorization (`Admin` / `User`)
- **Swagger / OpenAPI** documentation with a built-in "Authorize" button
- **Centralized exception handling** middleware returning RFC 7807 ProblemDetails
- **FluentValidation** for input validation
- **BCrypt** password hashing

## Solution structure

```
EmployeeManagement.slnx
└── src
    ├── EmployeeManagement.Domain          # Entities, base types, domain exceptions (no dependencies)
    ├── EmployeeManagement.Application      # DTOs, service interfaces, services, validators, mappings
    ├── EmployeeManagement.Infrastructure   # EF Core DbContext, repositories, JWT + password hashing
    └── EmployeeManagement.API              # Controllers, middleware, Program.cs, configuration
```

Dependency flow points inward: `API → Infrastructure → Application → Domain`.
The Application layer defines interfaces; Infrastructure implements them.

## Prerequisites

- [.NET 9 SDK](https://dotnet.microsoft.com/download)
- SQL Server (LocalDB ships with Visual Studio; the default connection string uses `(localdb)\MSSQLLocalDB`)
- EF Core CLI: `dotnet tool install --global dotnet-ef`

## Configuration

Settings live in [src/EmployeeManagement.API/appsettings.json](src/EmployeeManagement.API/appsettings.json):

```jsonc
"ConnectionStrings": {
  "DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=EmployeeManagementDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
},
"JwtSettings": {
  "Secret": "CHANGE_ME_TO_A_LONG_RANDOM_SECRET_AT_LEAST_32_CHARS_LONG_123456",
  "Issuer": "EmployeeManagement.API",
  "Audience": "EmployeeManagement.Client",
  "ExpiryMinutes": 60
}
```

> **Important:** replace the JWT `Secret` with a long random value (>= 32 chars) before deploying.
> Keep secrets out of source control — use `dotnet user-secrets` or environment variables in real environments.

## Database setup

The database is created/updated automatically on startup in **Development**. To do it manually:

```powershell
dotnet ef database update `
  --project src/EmployeeManagement.Infrastructure `
  --startup-project src/EmployeeManagement.API
```

To add a new migration after changing entities:

```powershell
dotnet ef migrations add <Name> `
  --project src/EmployeeManagement.Infrastructure `
  --startup-project src/EmployeeManagement.API `
  --output-dir Persistence/Migrations
```

Three departments (Engineering, Human Resources, Finance) are seeded automatically.

## Running

```powershell
dotnet run --project src/EmployeeManagement.API
```

Then open the Swagger UI at the app root, e.g. `https://localhost:7221/`.

## Authentication flow

1. `POST /api/auth/register` — create a user (returns a JWT)
2. `POST /api/auth/login` — authenticate (returns a JWT)
3. Click **Authorize** in Swagger and paste `Bearer {token}` (or send the `Authorization` header)
4. Call the protected employee endpoints

## Endpoints

| Method | Route                | Auth          | Description              |
|--------|----------------------|---------------|--------------------------|
| POST   | `/api/auth/register` | Anonymous     | Register a new user      |
| POST   | `/api/auth/login`    | Anonymous     | Log in, receive a JWT    |
| GET    | `/api/employees`     | Authenticated | List all employees       |
| GET    | `/api/employees/{id}`| Authenticated | Get an employee by id    |
| POST   | `/api/employees`     | Authenticated | Create an employee       |
| PUT    | `/api/employees/{id}`| Authenticated | Update an employee       |
| DELETE | `/api/employees/{id}`| **Admin** only| Delete an employee       |

## Error handling

All exceptions are handled centrally by `ExceptionHandlingMiddleware` and mapped to HTTP status codes:

| Exception                     | Status |
|-------------------------------|--------|
| `ValidationException`         | 400    |
| `UnauthorizedAccessException` | 401    |
| `NotFoundException`           | 404    |
| `ConflictException`           | 409    |
| (anything else)               | 500    |

Responses use the `application/problem+json` content type and include a `traceId`.
