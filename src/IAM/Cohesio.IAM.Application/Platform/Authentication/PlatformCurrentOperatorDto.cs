using System;
using System.Collections.Generic;
using Cohesio.IAM.Domain.Platform.Operators;

namespace Cohesio.IAM.Application.Platform.Authentication;

/// <summary>
/// Safe profile and informational UI permission summary returned by <c>GET /api/platform/v1/auth/me</c>.
/// Contains no credentials, password hashes, MFA secrets, or tokens.
/// </summary>
/// <param name="OperatorId">Domain identifier of the authenticated Platform Operator.</param>
/// <param name="IdentityUserId">Linked Platform ASP.NET Core Identity user identifier.</param>
/// <param name="Email">Operator email address from the isolated Platform Identity store.</param>
/// <param name="Status">Current domain lifecycle status of the Platform Operator.</param>
/// <param name="MfaEnabled">Indicates whether TOTP multi-factor authentication is currently enabled.</param>
/// <param name="EffectivePermissionCodes">Informational list of active Platform permission codes for UI rendering (not authoritative authorization evidence).</param>
public sealed record PlatformCurrentOperatorDto(
    Guid OperatorId,
    Guid IdentityUserId,
    string Email,
    PlatformOperatorStatus Status,
    bool MfaEnabled,
    IReadOnlyCollection<string> EffectivePermissionCodes);
