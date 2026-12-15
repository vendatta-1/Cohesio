
using Cohesio.BuildingBlocks.Application.Results;

namespace Cohesio.BuildingBlocks.Application.Tests.Results;

public sealed class PagedResultTests
{
    [Fact]
    public void Success_ShouldReturnPagedResultWithCorrectMetadata()
    {
        var items = new List<string> { "A", "B", "C" };

        var result = PagedResult<string>.Success(
            items, 25, 10, 2);

        Assert.True(result.IsSuccess);
        Assert.False(result.IsFailure);
        Assert.Equal(Error.None, result.Error);
        Assert.Equal(items, result.Items);
        Assert.Equal(25, result.TotalCount);
        Assert.Equal(10, result.PageSize);
        Assert.Equal(2, result.PageNumber);
    }

    [Fact]
    public void TotalPages_ShouldRoundUpWhenDivisionHasRemainder()
    {
        var result = PagedResult<string>.Success(
            ["A"], 25, 10, 1);

        Assert.Equal(3, result.TotalPages);
    }

    [Fact]
    public void TotalPages_ShouldReturnZeroWhenTotalCountIsZero()
    {
        var result = PagedResult<string>.Success(
            [], 0, 10, 1);

        Assert.Equal(0, result.TotalPages);
    }

    [Fact]
    public void HasPrevious_ShouldBeFalseOnFirstPage()
    {
        var result = PagedResult<string>.Success(
            ["A"], 25, 10, 1);

        Assert.False(result.HasPrevious);
    }

    [Fact]
    public void HasPrevious_ShouldBeTrueWhenPageNumberIsGreaterThanOne()
    {
        var result = PagedResult<string>.Success(
            ["A"], 25, 10, 2);

        Assert.True(result.HasPrevious);
    }

    [Fact]
    public void HasNext_ShouldBeTrueWhenAnotherPageExists()
    {
        var result = PagedResult<string>.Success(
            ["A"], 25, 10, 1);

        Assert.True(result.HasNext);
    }

    [Fact]
    public void HasNext_ShouldBeFalseOnLastPage()
    {
        var result = PagedResult<string>.Success(
            ["A"], 25, 10, 3);

        Assert.False(result.HasNext);
    }

    [Fact]
    public void HasNext_ShouldBeFalseWhenPageSizeEqualsTotalCount()
    {
        var result = PagedResult<string>.Success(
            ["A", "B", "C"], 3, 3, 1);

        Assert.False(result.HasNext);
        Assert.False(result.HasPrevious);
    }

    [Fact]
    public void Success_ShouldAllowPageSizeGreaterThanTotalCount()
    {
        var result = PagedResult<string>.Success(
            ["A", "B"], 2, 10, 1);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, result.TotalPages);
        Assert.False(result.HasNext);
    }

    [Fact]
    public void Success_ShouldAllowPageNumberBeyondLastPage()
    {
        var result = PagedResult<string>.Success(
            [], 25, 10, 5);

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Items);
        Assert.Equal(3, result.TotalPages);
        Assert.Equal(5, result.PageNumber);
        Assert.True(result.HasPrevious);
        Assert.False(result.HasNext);
    }

    [Fact]
    public void Success_ShouldAllowEmptyDataset()
    {
        var result = PagedResult<string>.Success(
            [], 0, 10, 1);

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Items);
        Assert.False(result.HasPrevious);
        Assert.False(result.HasNext);
    }

    [Fact]
    public void Success_ShouldThrowWhenItemsAreNull()
    {
        Assert.Throws<ArgumentNullException>(
            () => PagedResult<string>.Success(
                null!, 10, 5, 1));
    }

    [Fact]
    public void Success_ShouldThrowWhenTotalCountIsNegative()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => PagedResult<string>.Success(
                [], -1, 10, 1));
    }

    [Fact]
    public void Success_ShouldThrowWhenPageSizeIsZero()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => PagedResult<string>.Success(
                [], 10, 0, 1));
    }

    [Fact]
    public void Success_ShouldThrowWhenPageSizeIsNegative()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => PagedResult<string>.Success(
                [], 10, -1, 1));
    }

    [Fact]
    public void Success_ShouldThrowWhenPageNumberIsZero()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => PagedResult<string>.Success(
                [], 10, 10, 0));
    }

    [Fact]
    public void Success_ShouldThrowWhenPageNumberIsNegative()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => PagedResult<string>.Success(
                [], 10, 10, -1));
    }

    [Fact]
    public void Success_ShouldCreateDefensiveCopyOfItems()
    {
        var originalItems = new List<string> { "A", "B" };

        var result = PagedResult<string>.Success(
            originalItems, 2, 10, 1);

        originalItems.Add("C");

        Assert.Equal(2, result.Items.Count);
        Assert.DoesNotContain("C", result.Items);
    }

    [Fact]
    public void Items_ShouldBeReadOnly()
    {
        var result = PagedResult<string>.Success(
            ["A", "B"], 2, 10, 1);

        Assert.IsAssignableFrom<IReadOnlyList<string>>(result.Items);
        Assert.IsNotType<List<string>>(result.Items);
    }

    [Fact]
    public void Failure_ShouldReturnFailedResultWithEmptyItems()
    {
        var error = Error.Failure(
            TestErrorCodes.GeneralFailure,
            "Something went wrong.");

        var result = PagedResult<string>.Failure(error);

        Assert.False(result.IsSuccess);
        Assert.True(result.IsFailure);
        Assert.Equal(error, result.Error);
        Assert.Empty(result.Items);
        Assert.Equal(0, result.TotalCount);
        Assert.Equal(1, result.PageSize);
        Assert.Equal(1, result.PageNumber);
        Assert.Equal(0, result.TotalPages);
        Assert.False(result.HasPrevious);
        Assert.False(result.HasNext);
    }

    [Fact]
    public void Failure_ShouldThrowWhenErrorIsNull()
    {
        Assert.Throws<ArgumentNullException>(
            () => PagedResult<string>.Failure(null!));
    }

    [Fact]
    public void Failure_ShouldThrowWhenErrorIsNone()
    {
        Assert.Throws<ArgumentException>(
            () => PagedResult<string>.Failure(Error.None));
    }
}
