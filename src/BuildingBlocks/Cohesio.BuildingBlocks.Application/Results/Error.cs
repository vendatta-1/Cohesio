namespace Cohesio.BuildingBlocks.Application.Results;

/// <summary>
/// Describes an application error by its code, message, and category.
/// </summary>
public sealed record Error
{
    // Special sentinel representing the absence of an error.
    // It intentionally has an empty code.
    /// <summary>
    /// Gets the sentinel error representing the absence of an error.
    /// </summary>
    public static readonly Error None =
        new(string.Empty, string.Empty, ErrorType.Failure);

    // Normal errors must have a valid, non-empty error code.
    /// <summary>
    /// Initializes a new instance of the <see cref="Error"/> record.
    /// </summary>
    /// <param name="code">The code identifying the error.</param>
    /// <param name="message">A description of the error.</param>
    /// <param name="errorType">The category of the error.</param>
    public Error(IErrorCode code, string message, ErrorType errorType)
    {
        ArgumentNullException.ThrowIfNull(code);
        ArgumentNullException.ThrowIfNull(message);

        ArgumentException.ThrowIfNullOrWhiteSpace(code.Value);

        Code = code.Value;
        Message = message;
        ErrorType = errorType;
    }

    // Private constructor reserved for the Error.None sentinel.
    /// <summary>
    /// Initializes an error from its string values for internal sentinel construction.
    /// </summary>
    /// <param name="code">The string code identifying the error.</param>
    /// <param name="message">A description of the error.</param>
    /// <param name="errorType">The category of the error.</param>
    private Error(string code, string message, ErrorType errorType)
    {
        Code = code;
        Message = message;
        ErrorType = errorType;
    }

    /// <summary>
    /// Gets the string code identifying the error.
    /// </summary>
    public string Code { get; }

    /// <summary>
    /// Gets the description of the error.
    /// </summary>
    public string Message { get; }

    /// <summary>
    /// Gets the category of the error.
    /// </summary>
    public ErrorType ErrorType { get; }

    /// <summary>
    /// Creates an error representing a general failure.
    /// </summary>
    /// <param name="code">The code identifying the error.</param>
    /// <param name="description">A description of the error.</param>
    /// <returns>The created failure error.</returns>
    public static Error Failure(IErrorCode code, string description) =>
        new(code, description, ErrorType.Failure);

    /// <summary>
    /// Creates an error representing a missing resource.
    /// </summary>
    /// <param name="code">The code identifying the error.</param>
    /// <param name="description">A description of the error.</param>
    /// <returns>The created not-found error.</returns>
    public static Error NotFound(IErrorCode code, string description) =>
        new(code, description, ErrorType.NotFound);

    /// <summary>
    /// Creates an error representing an unauthenticated request.
    /// </summary>
    /// <param name="code">The code identifying the error.</param>
    /// <param name="description">A description of the error.</param>
    /// <returns>The created unauthorized error.</returns>
    public static Error Unauthorized(IErrorCode code, string description) =>
        new(code, description, ErrorType.Unauthorized);

    /// <summary>
    /// Creates an error representing a conflicting operation or state.
    /// </summary>
    /// <param name="code">The code identifying the error.</param>
    /// <param name="description">A description of the error.</param>
    /// <returns>The created conflict error.</returns>
    public static Error Conflict(IErrorCode code, string description) =>
        new(code, description, ErrorType.Conflict);

    /// <summary>
    /// Creates an error representing invalid input or state validation.
    /// </summary>
    /// <param name="code">The code identifying the error.</param>
    /// <param name="description">A description of the error.</param>
    /// <returns>The created validation error.</returns>
    public static Error Validation(IErrorCode code, string description) =>
        new(code, description, ErrorType.Validation);

    /// <summary>
    /// Creates an error representing an operation that is not permitted.
    /// </summary>
    /// <param name="code">The code identifying the error.</param>
    /// <param name="description">A description of the error.</param>
    /// <returns>The created forbidden error.</returns>
    public static Error Forbidden(IErrorCode code, string description) =>
        new(code, description, ErrorType.Forbidden);
}