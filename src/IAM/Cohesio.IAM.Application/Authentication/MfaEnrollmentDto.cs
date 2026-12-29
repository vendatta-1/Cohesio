namespace Cohesio.IAM.Application.Authentication;

/// <summary>
/// Contains the TOTP shared secret and standard <c>otpauth://</c> provisioning URI returned when starting MFA enrollment.
/// </summary>
/// <param name="SharedKey">Formatted Base32 authenticator key for manual entry into an authenticator app.</param>
/// <param name="AuthenticatorUri">Standard <c>otpauth://totp/...</c> URI suitable for QR code rendering.</param>
public sealed record MfaEnrollmentDto(
    string SharedKey,
    string AuthenticatorUri);
