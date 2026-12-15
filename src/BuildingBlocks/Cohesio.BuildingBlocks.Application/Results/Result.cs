namespace Cohesio.BuildingBlocks.Application.Results;

/// <summary>
/// Represents the outcome of an application operation.
/// </summary>
public class Result
{
    private readonly IReadOnlyList<ValidationError> _validationErrors;
    /// <summary>
    /// Initializes a new instance of the <see cref="Result"/> class.
    /// </summary>
    /// <param name="isSuccess">Whether the operation succeeded.</param>
    /// <param name="error">The associated error, or <see cref="Error.None"/> when the operation succeeded.</param>
    protected Result(
        bool isSuccess,
        Error error,
        IEnumerable<ValidationError>? validationErrors = null)
    {
        ArgumentNullException.ThrowIfNull(error);

        var errors = validationErrors?.ToArray() ?? [];

        if (isSuccess && error != Error.None ||
            !isSuccess && error == Error.None)
        {
            throw new ArgumentException(
                "Invalid result state.",
                nameof(error));
        }

        if (isSuccess && errors.Length > 0)
            throw new ArgumentException(
                "A successful result cannot contain validation errors.",
                nameof(validationErrors));

        IsSuccess = isSuccess;
        Error = error;
        _validationErrors = Array.AsReadOnly(errors);
    }

    /// <summary>
    /// Gets whether the operation succeeded.
    /// </summary>
    public bool IsSuccess { get; }

    /// <summary>
    /// Gets whether the operation failed.
    /// </summary>
    public bool IsFailure => !IsSuccess;

    /// <summary>
    /// Gets the error associated with a failed operation, or <see cref="Error.None"/> on success.
    /// </summary>
    public Error Error { get; }

    /// <summary>
    /// Gets the validation errors associated with the result, if any.
    /// </summary>
    public IReadOnlyList<ValidationError> ValidationErrors => _validationErrors;

    /// <summary>
    /// Creates a successful result without a value.
    /// </summary>
    /// <returns>A successful result.</returns>
    public static Result Success() =>
        new(true, Error.None);

    /// <summary>
    /// Creates a failed result without a value.
    /// </summary>
    /// <param name="error">The error describing the failure.</param>
    /// <returns>A failed result.</returns>
    public static Result Failure(Error error) =>
        new(false, error);

    /// <summary>
    /// Creates a failed result with validation details.
    /// </summary>
    /// <param name="error">The error describing the failure.</param>
    /// <param name="validationErrors">The validation errors associated with the failure.</param>
    /// <returns>A failed result containing the validation details.</returns>
    public static Result Failure(
        Error error,
        IEnumerable<ValidationError> validationErrors)
    {
        ArgumentNullException.ThrowIfNull(validationErrors);

        return new Result(false, error, validationErrors);
    }

    /// <summary>
    /// Creates a successful result containing the specified value.
    /// </summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="value">The value returned by the operation.</param>
    /// <returns>A successful result containing <paramref name="value"/>.</returns>
    public static Result<T> Success<T>(T value)
    {
        ArgumentNullException.ThrowIfNull(value);

        return new Result<T>(true, Error.None, value);
    }

    /// <summary>
    /// Creates a failed result with no value.
    /// </summary>
    /// <typeparam name="T">The type of the value that would have been returned.</typeparam>
    /// <param name="error">The error describing the failure.</param>
    /// <returns>A failed result.</returns>
    public static Result<T> Failure<T>(Error error) =>
        new(false, error, default!);

    /// <summary>
    /// Creates a failed result with validation details.
    /// </summary>
    /// <typeparam name="T">The type of the value that would have been returned.</typeparam>
    /// <param name="error">The error describing the failure.</param>
    /// <param name="validationErrors">The validation errors associated with the failure.</param>
    /// <returns>A failed result containing the validation details.</returns>
    public static Result<T> Failure<T>(
        Error error,
        IEnumerable<ValidationError> validationErrors)
    {
        ArgumentNullException.ThrowIfNull(validationErrors);

        return new Result<T>(false, error, default!, validationErrors);
    }
}