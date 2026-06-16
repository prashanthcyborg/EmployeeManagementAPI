namespace EmployeeManagement.Domain.Common;

/// <summary>
/// Base type that all persisted entities inherit from. Provides an identity
/// and standard audit timestamps managed by the DbContext.
/// </summary>
public abstract class BaseEntity
{
    public int Id { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
