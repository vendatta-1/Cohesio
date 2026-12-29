using System.Collections.Generic;

namespace Cohesio.IAM.Application.Authentication;

/// <summary>
/// Carries freshly generated single-use MFA recovery codes returned strictly once upon enrollment confirmation.
/// </summary>
/// <param name="RecoveryCodes">Single-use recovery codes that must be stored securely by the user and are never retrievable later.</param>
public sealed record MfaRecoveryCodesDto(IReadOnlyCollection<string> RecoveryCodes);
