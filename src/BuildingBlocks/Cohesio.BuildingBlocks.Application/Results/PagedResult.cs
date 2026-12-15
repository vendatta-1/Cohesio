namespace Cohesio.BuildingBlocks.Application.Results;

/// <summary>
/// Represents the result of an operation that returns a page of values.
/// </summary>
/// <typeparam name="T">The type of items in the page.</typeparam>
public sealed class PagedResult<T> : Result
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PagedResult{T}"/> class.
    /// </summary>
    /// <param name="items">The items on the current page.</param>
    /// <param name="totalCount">The total number of items across all pages.</param>
    /// <param name="pageSize">The maximum number of items per page.</param>
    /// <param name="pageNumber">The one-based number of the current page.</param>
    /// <param name="isSuccess">Whether the operation succeeded.</param>
    /// <param name="error">The error associated with a failed operation, or <see cref="Error.None"/> on success.</param>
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

    /// <summary>
    /// Gets the items on the current page.
    /// </summary>
    public IReadOnlyList<T> Items { get; }

    /// <summary>
    /// Gets the total number of items across all pages.
    /// </summary>
    public int TotalCount { get; }

    /// <summary>
    /// Gets the maximum number of items per page.
    /// </summary>
    public int PageSize { get; }

    /// <summary>
    /// Gets the one-based number of the current page.
    /// </summary>
    public int PageNumber { get; }

    /// <summary>
    /// Gets the total number of pages, or zero when there are no items.
    /// </summary>
    public int TotalPages =>
        TotalCount == 0
            ? 0
            : (int)Math.Ceiling((double)TotalCount / PageSize);

    /// <summary>
    /// Gets whether a page precedes the current page.
    /// </summary>
    public bool HasPrevious => PageNumber > 1;

    /// <summary>
    /// Gets whether a page follows the current page.
    /// </summary>
    public bool HasNext => PageNumber < TotalPages;

    /// <summary>
    /// Creates a successful paged result containing the specified items and page metadata.
    /// </summary>
    /// <param name="items">The items on the current page.</param>
    /// <param name="totalCount">The total number of items across all pages.</param>
    /// <param name="pageSize">The maximum number of items per page.</param>
    /// <param name="pageNumber">The one-based number of the current page.</param>
    /// <returns>A successful paged result.</returns>
    public static PagedResult<T> Success(
        IReadOnlyList<T> items,
        int totalCount,
        int pageSize,
        int pageNumber) =>
        new(items, totalCount, pageSize, pageNumber, true, Error.None);

    /// <summary>
    /// Creates a failed paged result with no items.
    /// </summary>
    /// <param name="error">The error describing the failure.</param>
    /// <returns>A failed paged result.</returns>
    public new static PagedResult<T> Failure(Error error) =>
        new(
            Array.Empty<T>(),
            0,
            1,
            1,
            false,
            error);
}