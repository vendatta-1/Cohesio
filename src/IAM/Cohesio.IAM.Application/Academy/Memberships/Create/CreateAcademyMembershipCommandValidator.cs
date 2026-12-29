using FluentValidation;

namespace Cohesio.IAM.Application.Academy.Memberships.Create;

/// <summary>Validates input identifiers for <see cref="CreateAcademyMembershipCommand"/>.</summary>
public sealed class CreateAcademyMembershipCommandValidator : AbstractValidator<CreateAcademyMembershipCommand>
{
    /// <summary>Ensures both Academy and AcademyAccount identifiers are supplied.</summary>
    public CreateAcademyMembershipCommandValidator()
    {
        RuleFor(x => x.AcademyId).NotEmpty();
        RuleFor(x => x.AcademyAccountId).NotEmpty();
    }
}
