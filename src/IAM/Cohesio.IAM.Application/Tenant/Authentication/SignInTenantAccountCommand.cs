using System;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.IAM.Application.Authentication;

namespace Cohesio.IAM.Application.Tenant.Authentication;

/// <summary>
/// Command to sign in a Tenant Administration account using primary email and password credentials.
/// Sensitive credential fields are redacted from <see cref="ToString"/> output.
/// </summary>
/// <param name="Email">Tenant account email address.</param>
/// <param name="Password">Plaintext password verified via the isolated Tenant ASP.NET Core Identity store.</param>
/// <param name="RequestedTenantId">Optional Tenant identifier to bind into the issued token when the account holds an active membership.</param>
/// <param name="UserAgent">Optional client User-Agent metadata.</param>
/// <param name="IpAddress">Optional client IP address metadata.</param>
public sealed record SignInTenantAccountCommand(
    string Email,
    string Password,
    Guid? RequestedTenantId = null,
    string? UserAgent = null,
    string? IpAddress = null) : ICommand<AuthSignInOutcomeDto>
{
    /// <summary>Returns a redacted representation preventing password leakage in logs.</summary>
    public override string ToString() =>
        $"{nameof(SignInTenantAccountCommand)} {{ Email = {Email}, Password = [REDACTED], RequestedTenantId = {RequestedTenantId} }}";
}
