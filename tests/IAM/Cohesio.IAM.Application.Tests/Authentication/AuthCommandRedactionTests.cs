using System;
using Cohesio.IAM.Application.Academy.Authentication;
using Cohesio.IAM.Application.Platform.Authentication;
using Cohesio.IAM.Application.Tenant.Authentication;
using Xunit;

namespace Cohesio.IAM.Application.Tests.Authentication;

/// <summary>
/// Verifies that all sensitive authentication commands redact passwords, reset tokens, refresh tokens,
/// and MFA codes from <see cref="object.ToString"/> output to prevent accidental secret leakage in logs.
/// </summary>
public sealed class AuthCommandRedactionTests
{
    [Fact]
    public void Sensitive_auth_commands_never_expose_secrets_in_ToString()
    {
        const string secretPassword = "SuperSecret!Password999";
        const string secretToken = "OpaqueResetOrRefreshTokenValue_XYZ123";
        const string secretCode = "654321";

        var academyId = Guid.NewGuid();

        string[] representations =
        [
            new SignInPlatformOperatorCommand("op@cohesio.io", secretPassword).ToString(),
            new ResetPlatformPasswordCommand(secretToken, secretPassword).ToString(),
            new ChangePlatformPasswordCommand(secretPassword, "New" + secretPassword).ToString(),
            new RefreshPlatformSessionCommand(secretToken).ToString(),
            new VerifyPlatformMfaCommand(secretToken, secretCode).ToString(),
            new ConfirmPlatformMfaEnrollmentCommand(secretCode).ToString(),
            new DisablePlatformMfaCommand(secretPassword, secretCode).ToString(),

            new SignInTenantAccountCommand("admin@tenant.io", secretPassword).ToString(),
            new ResetTenantPasswordCommand(secretToken, secretPassword).ToString(),
            new ChangeTenantPasswordCommand(secretPassword, "New" + secretPassword).ToString(),
            new RefreshTenantSessionCommand(secretToken).ToString(),
            new VerifyTenantMfaCommand(secretToken, secretCode).ToString(),
            new ConfirmTenantMfaEnrollmentCommand(secretCode).ToString(),
            new DisableTenantMfaCommand(secretPassword, secretCode).ToString(),

            new LoginAcademyAccountCommand(academyId, "student@edu.io", secretPassword).ToString(),
            new RegisterAcademyStudentCommand(academyId, "student@edu.io", secretPassword, "Student").ToString(),
            new VerifyAcademyEmailCommand(academyId, "student@edu.io", secretToken).ToString(),
            new ResetAcademyPasswordCommand(academyId, secretToken, secretPassword).ToString(),
            new ChangeAcademyPasswordCommand(academyId, secretPassword, "New" + secretPassword).ToString(),
            new RefreshAcademySessionCommand(academyId, secretToken).ToString(),
            new VerifyAcademyMfaCommand(academyId, secretToken, secretCode).ToString(),
            new ConfirmAcademyMfaEnrollmentCommand(academyId, secretCode).ToString(),
            new DisableAcademyMfaCommand(academyId, secretPassword, secretCode).ToString()
        ];

        foreach (var text in representations)
        {
            Assert.Contains("[REDACTED]", text);
            Assert.DoesNotContain(secretPassword, text);
            Assert.DoesNotContain(secretToken, text);
            Assert.DoesNotContain(secretCode, text);
        }
    }
}
