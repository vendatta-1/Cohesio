using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.IAM.Application.Authentication;

namespace Cohesio.IAM.Application.Platform.Authentication;

/// <summary>
/// Command to authenticate a Platform Operator using primary email and password credentials.
/// Sensitive credential fields are redacted from <see cref="ToString"/> output.
/// </summary>
/// <param name="Email">Platform Operator email address.</param>
/// <param name="Password">Plaintext password verified exclusively through ASP.NET Core Identity password hashing.</param>
/// <param name="UserAgent">Optional client User-Agent metadata recorded on the issued session.</param>
/// <param name="IpAddress">Optional client IP address metadata recorded on the issued session.</param>
public sealed record SignInPlatformOperatorCommand(
    string Email,
    string Password,
    string? UserAgent = null,
    string? IpAddress = null) : ICommand<AuthSignInOutcomeDto>
{
    /// <summary>Returns a redacted representation preventing plaintext password leakage in logs.</summary>
    public override string ToString() =>
        $"{nameof(SignInPlatformOperatorCommand)} {{ Email = {Email}, Password = [REDACTED], UserAgent = {UserAgent}, IpAddress = {IpAddress} }}";
}
