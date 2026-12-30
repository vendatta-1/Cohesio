using FluentValidation;

namespace Cohesio.Billing.Application.Invoices;

/// <summary>Validates <see cref="RecordPaymentCommand"/>.</summary>
public sealed class RecordPaymentCommandValidator : AbstractValidator<RecordPaymentCommand>
{
    public RecordPaymentCommandValidator()
    {
        RuleFor(x => x.BillingRecordId).NotEmpty();
        RuleFor(x => x.Provider).NotEmpty().MaximumLength(64);
    }
}
