using FluentValidation;

namespace Cohesio.Billing.Application.Subscriptions;

/// <summary>Validates <see cref="SubscribeTenantCommand"/>.</summary>
public sealed class SubscribeTenantCommandValidator : AbstractValidator<SubscribeTenantCommand>
{
    public SubscribeTenantCommandValidator()
    {
        RuleFor(x => x.PlanVersionId).NotEmpty();
    }
}
