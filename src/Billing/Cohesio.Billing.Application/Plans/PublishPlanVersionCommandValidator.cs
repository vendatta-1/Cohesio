using FluentValidation;

namespace Cohesio.Billing.Application.Plans;

/// <summary>Validates <see cref="PublishPlanVersionCommand"/>.</summary>
public sealed class PublishPlanVersionCommandValidator : AbstractValidator<PublishPlanVersionCommand>
{
    public PublishPlanVersionCommandValidator()
    {
        RuleFor(x => x.PlanId).NotEmpty();
        RuleFor(x => x.Price).GreaterThanOrEqualTo(0);
        RuleFor(x => x.MaxAcademies).GreaterThan(0);
        RuleFor(x => x.MaxBranchesPerAcademy).GreaterThan(0);
        RuleFor(x => x.MaxUsers).GreaterThan(0);
    }
}
