namespace Cohesio.BuildingBlocks.Domain.Exceptions;

/// <summary>
/// Represents an operation that violates a domain invariant.
/// </summary>
public class DomainRuleViolationException : DomainException
{
    public DomainRuleViolationException(string message) : 
        base(message)
    {
    }

    public DomainRuleViolationException(string message, Exception innerException) :
        base(message, innerException)
    {
    }
}