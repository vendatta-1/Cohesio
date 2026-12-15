using Cohesio.BuildingBlocks.Application.Abstractions.Pagination;

namespace Cohesio.BuildingBlocks.Application.Tests.Abstractions.Pagination;

public sealed class PaginationRequestTests
{
    [Fact]
    public void Constructor_ShouldPreservePositivePageNumberAndSize()
    {
        var request = new PaginationRequest(2, 25);

        Assert.Equal(2, request.PageNumber);
        Assert.Equal(25, request.PageSize);
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(-1, 10)]
    [InlineData(1, 0)]
    [InlineData(1, -1)]
    public void Constructor_ShouldRejectNonPositivePageNumberOrSize(
        int pageNumber,
        int pageSize)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new PaginationRequest(pageNumber, pageSize));
    }

    [Fact]
    public void RepresentativePagedQuery_ShouldExposeItsPaginationRequest()
    {
        var pagination = new PaginationRequest(3, 50);
        var query = new SamplePagedQuery(pagination);

        Assert.Same(pagination, query.Pagination);
    }

    private sealed record SamplePagedQuery(PaginationRequest Pagination) : IPagedQuery;
}