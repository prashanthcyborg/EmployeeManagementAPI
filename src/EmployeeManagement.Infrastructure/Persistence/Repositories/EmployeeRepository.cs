using EmployeeManagement.Application.Interfaces.Persistence;
using EmployeeManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.Infrastructure.Persistence.Repositories;

public class EmployeeRepository : IEmployeeRepository
{
    private readonly ApplicationDbContext _context;

    public EmployeeRepository(ApplicationDbContext context) => _context = context;

    public async Task<IReadOnlyList<Employee>> GetAllAsync(CancellationToken ct = default) =>
        await _context.Employees
            .AsNoTracking()
            .Include(e => e.Department)
            .OrderBy(e => e.Id)
            .ToListAsync(ct);

    public async Task<Employee?> GetByIdAsync(int id, CancellationToken ct = default) =>
        await _context.Employees
            .Include(e => e.Department)
            .FirstOrDefaultAsync(e => e.Id == id, ct);

    public async Task<bool> EmailExistsAsync(string email, int? excludeId = null, CancellationToken ct = default) =>
        await _context.Employees
            .AnyAsync(e => e.Email == email && (excludeId == null || e.Id != excludeId), ct);

    public async Task<bool> DepartmentExistsAsync(int departmentId, CancellationToken ct = default) =>
        await _context.Departments.AnyAsync(d => d.Id == departmentId, ct);

    public async Task AddAsync(Employee employee, CancellationToken ct = default) =>
        await _context.Employees.AddAsync(employee, ct);

    public void Update(Employee employee) => _context.Employees.Update(employee);

    public void Remove(Employee employee) => _context.Employees.Remove(employee);

    public async Task<int> SaveChangesAsync(CancellationToken ct = default) =>
        await _context.SaveChangesAsync(ct);
}
