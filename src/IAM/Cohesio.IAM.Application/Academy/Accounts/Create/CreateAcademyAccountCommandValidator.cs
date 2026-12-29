using FluentValidation;

namespace Cohesio.IAM.Application.Academy.Accounts.Create;

/// <summary>Validates input fields for <see cref="CreateAcademyAccountCommand"/> before domain execution.</summary>
public sealed class CreateAcademyAccountCommandValidator : AbstractValidator<CreateAcademyAccountCommand>
{
    /// <summary>Configures required Academy, Identity user, login identifier, and optional email constraints.</summary>
    public CreateAcademyAccountCommandValidator()
    {
        RuleFor(x => x.AcademyId).NotEmpty();
        RuleFor(x => x.IdentityUserId).NotEmpty();
        RuleFor(x => x.LoginIdentifier).NotEmpty().MaximumLength(256);
        RuleFor(x => x.Email).EmailAddress().MaximumLength(256).When(x => !string.IsNullOrWhiteSpace(x.Email));
    }
}
