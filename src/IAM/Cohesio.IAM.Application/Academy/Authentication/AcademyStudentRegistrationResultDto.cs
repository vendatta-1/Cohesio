namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>
/// Anti-enumeration response returned by public Academy student self-registration.
/// Deliberately omits account IDs and existence indicators so callers cannot probe registered emails.
/// </summary>
/// <param name="RequiresEmailVerification">Indicates whether email verification must be completed before sign-in.</param>
/// <param name="Message">Generic user-facing confirmation message.</param>
public sealed record AcademyStudentRegistrationResultDto(
    bool RequiresEmailVerification,
    string Message);
