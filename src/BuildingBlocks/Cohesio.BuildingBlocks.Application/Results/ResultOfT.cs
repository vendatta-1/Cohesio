namespace Cohesio.BuildingBlocks.Application.Results;

/// <summary>
/// Represents the outcome of an application operation that returns a value.
/// </summary>
public sealed class Result<TValue> : Result
{
    private readonly TValue _value;

    /// <summary>
    /// Initializes a new instance of the <see cref="Result{TValue}"/> class.
    /// </summary>
    /// <param name="isSuccess">Whether the operation succeeded.</param>
    /// <param name="error">The associated error, or <see cref="Error.None"/> when the operation succeeded.</param>
    /// <param name="value">The value returned by a successful operation.</param>
    internal Result(
        bool isSuccess,
        Error error,
        TValue value,
        IEnumerable<ValidationError>? validationErrors = null)
        : base(isSuccess, error, validationErrors)
    {
        if (isSuccess)
            ArgumentNullException.ThrowIfNull(value);

        _value = value;
    }

    /// <summary>
    /// Gets the value returned by a successful operation.
    /// </summary>
    /// <exception cref="InvalidOperationException">The result represents a failed operation.</exception>
    public TValue Value =>
        IsSuccess
            ? _value
            : throw new InvalidOperationException(
                "Cannot access the value of a failed result.");
}