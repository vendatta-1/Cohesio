namespace Cohesio.BuildingBlocks.Application.Exceptions;

/// <summary>
/// Represents an exception raised by application-layer operations.
/// </summary>
public class CohesioApplicationException:Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CohesioApplicationException"/> class with a message and inner exception.
    /// </summary>
    /// <param name="message">The message describing the exception.</param>
    /// <param name="innerException">The exception that caused the current exception.</param>
    public CohesioApplicationException(string message, Exception innerException) : base(message, innerException)
    {
        
    }
    /// <summary>
    /// Initializes a new instance of the <see cref="CohesioApplicationException"/> class with a message.
    /// </summary>
    /// <param name="message">The message describing the exception.</param>
    public CohesioApplicationException(string message)
        : base(message)
    {
    }
}