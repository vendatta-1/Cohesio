using Cohesio.BuildingBlocks.Application.Abstractions.Pagination;
using Cohesio.BuildingBlocks.Application.Validators;

namespace Cohesio.BuildingBlocks.Application.Tests.Validators;

public sealed class PaginationRequestValidatorTests
{
    private readonly PaginationRequestValidator _validator = new();

    [Theory]
    [InlineData(1, 1)]
    [InlineData(2, 999)]
    public void Validate_ShouldAcceptPositivePageValuesWithinMaximum(
        int pageNumber,
        int pageSize)
    {
        var result = _validator.Validate(new PaginationRequest(pageNumber, pageSize));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_ShouldRejectPageSizeAtMaximumBoundary()
    {
        var result = _validator.Validate(new PaginationRequest(1, 1000));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(PaginationRequest.PageSize));
    }
}