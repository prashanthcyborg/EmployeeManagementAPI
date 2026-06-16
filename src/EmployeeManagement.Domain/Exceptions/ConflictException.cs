namespace EmployeeManagement.Domain.Exceptions;

/// <summary>Thrown when an operation conflicts with current state (e.g. duplicate email). Maps to HTTP 409.</summary>
public class ConflictException : Exception
{
    public ConflictException(string message) : base(message) { }
}
