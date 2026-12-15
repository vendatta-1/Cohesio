namespace Cohesio.BuildingBlocks.Application.Results;

/// <summary>
/// Represents the outcome of an application operation that returns a value.
/// </summary>
public sealed class Result<TValue> : Result
{
    private readonly TValue _value;

    internal Result(bool isSuccess, Error error, TValue value)
        : base(isSuccess, error)
    {
        if (isSuccess)
            ArgumentNullException.ThrowIfNull(value);

        _value = value;
    }

    public TValue Value =>
        IsSuccess
            ? _value
            : throw new InvalidOperationException(
                "Cannot access the value of a failed result.");
}