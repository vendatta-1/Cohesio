using Cohesio.BuildingBlocks.Application.Abstractions.Pagination;
using FluentValidation;

namespace Cohesio.BuildingBlocks.Application.Validators;

public sealed class PaginationRequestValidator : AbstractValidator<PaginationRequest>
{
    public PaginationRequestValidator()
    {
        RuleFor(x => x.PageNumber)
            .GreaterThan(0);
        RuleFor(x => x.PageSize)
            .GreaterThan(0)
            .LessThan(1000);
    }
}