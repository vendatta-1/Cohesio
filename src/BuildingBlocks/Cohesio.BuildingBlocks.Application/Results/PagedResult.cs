namespace Cohesio.BuildingBlocks.Application.Results;

public sealed class PagedResult<T> : Result
{
    private PagedResult(
        IReadOnlyList<T> items,
        int totalCount,
        int pageSize,
        int pageNumber,
        bool isSuccess,
        Error error)
        : base(isSuccess, error)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(totalCount);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pageSize);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pageNumber);

        ArgumentNullException.ThrowIfNull(items);

        Items = Array.AsReadOnly(items.ToArray());
        TotalCount = totalCount;
        PageSize = pageSize;
        PageNumber = pageNumber;
    }

    public IReadOnlyList<T> Items { get; }

    public int TotalCount { get; }

    public int PageSize { get; }

    public int PageNumber { get; }

    public int TotalPages =>
        TotalCount == 0
            ? 0
            : (int)Math.Ceiling((double)TotalCount / PageSize);

    public bool HasPrevious => PageNumber > 1;

    public bool HasNext => PageNumber < TotalPages;

    public static PagedResult<T> Success(
        IReadOnlyList<T> items,
        int totalCount,
        int pageSize,
        int pageNumber) =>
        new(items, totalCount, pageSize, pageNumber, true, Error.None);

    public new static PagedResult<T> Failure(Error error) =>
        new(
            Array.Empty<T>(),
            0,
            1,
            1,
            false,
            error);
}