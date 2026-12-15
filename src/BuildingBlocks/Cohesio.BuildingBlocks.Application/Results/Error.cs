namespace Cohesio.BuildingBlocks.Application.Results;

public sealed record Error
{
    // Special sentinel representing the absence of an error.
    // It intentionally has an empty code.
    public static readonly Error None =
        new(string.Empty, string.Empty, ErrorType.Failure);

    // Normal errors must have a valid, non-empty error code.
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
    private Error(string code, string message, ErrorType errorType)
    {
        Code = code;
        Message = message;
        ErrorType = errorType;
    }

    public string Code { get; }

    public string Message { get; }

    public ErrorType ErrorType { get; }

    public static Error Failure(IErrorCode code, string description) =>
        new(code, description, ErrorType.Failure);

    public static Error NotFound(IErrorCode code, string description) =>
        new(code, description, ErrorType.NotFound);

    public static Error Unauthorized(IErrorCode code, string description) =>
        new(code, description, ErrorType.Unauthorized);

    public static Error Conflict(IErrorCode code, string description) =>
        new(code, description, ErrorType.Conflict);

    public static Error Validation(IErrorCode code, string description) =>
        new(code, description, ErrorType.Validation);

    public static Error Forbidden(IErrorCode code, string description) =>
        new(code, description, ErrorType.Forbidden);
}