using FluentValidation;

namespace Cohesio.Billing.Application.Plans;

/// <summary>Validates <see cref="CreatePlanCommand"/>.</summary>
public sealed class CreatePlanCommandValidator : AbstractValidator<CreatePlanCommand>
{
    public CreatePlanCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(80);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Price).GreaterThanOrEqualTo(0);
        RuleFor(x => x.MaxAcademies).GreaterThan(0);
        RuleFor(x => x.MaxBranchesPerAcademy).GreaterThan(0);
        RuleFor(x => x.MaxUsers).GreaterThan(0);
    }
}
