using System;
using System.Collections.Generic;

namespace Cohesio.IAM.Application.Authentication;

/// <summary>
/// Standard response contract returned by sign-in and MFA verification operations across IAM contexts.
/// </summary>
/// <param name="Status">Whether the caller is fully authenticated or must satisfy an MFA challenge.</param>
/// <param name="Assurance">Authentication assurance level (<c>Aal1</c> or <c>Aal2</c>) when authenticated.</param>
/// <param name="AuthenticatedAtUtc">UTC timestamp recorded when authentication succeeded.</param>
/// <param name="Tokens">Issued JWT access and refresh token pair when <paramref name="Status"/> is <see cref="AuthStatus.Authenticated"/>; otherwise <c>null</c>.</param>
/// <param name="MfaChallengeId">Opaque short-lived MFA challenge identifier when <paramref name="Status"/> is <see cref="AuthStatus.MfaRequired"/>; otherwise <c>null</c>.</param>
/// <param name="AvailableMfaMethods">Supported second-factor methods for the pending challenge (for example, <c>totp</c>, <c>recovery_code</c>).</param>
/// <param name="ActorId">Domain identifier of the authenticated actor when authentication succeeded.</param>
/// <param name="ContextId">Optional active Tenant ID or Academy ID bound into the issued token.</param>
public sealed record AuthSignInOutcomeDto(
    AuthStatus Status,
    AuthAssuranceLevel? Assurance,
    DateTimeOffset? AuthenticatedAtUtc,
    AuthTokenPairDto? Tokens,
    string? MfaChallengeId,
    IReadOnlyCollection<string> AvailableMfaMethods,
    Guid? ActorId,
    Guid? ContextId);
