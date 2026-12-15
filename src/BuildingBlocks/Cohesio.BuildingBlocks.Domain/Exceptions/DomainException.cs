namespace Cohesio.BuildingBlocks.Domain.Exceptions;

/// <summary>
/// Represents the base exception for domain-related failures.
/// </summary>
public abstract class DomainException : Exception
{
    protected DomainException(string message)
        : base(message)
    {
    }

    protected DomainException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}