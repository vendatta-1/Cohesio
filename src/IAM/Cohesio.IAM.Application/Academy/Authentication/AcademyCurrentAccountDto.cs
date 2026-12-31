using System;
using System.Collections.Generic;
using Cohesio.IAM.Domain.Academy.Accounts;
using Cohesio.IAM.Domain.Academy.Memberships;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>
/// Safe profile and membership summary returned by <c>GET /api/v1/academy/iam/academies/{academyId}/auth/me</c>.
/// Excludes all credentials, password hashes, MFA secrets, and tokens.
/// </summary>
/// <param name="AcademyId">Trusted Academy identifier for the current execution context.</param>
/// <param name="AccountId">Domain identifier of the authenticated Academy Account.</param>
/// <param name="IdentityUserId">Linked Academy ASP.NET Core Identity user identifier.</param>
/// <param name="Email">Email address from the isolated Academy Identity store.</param>
/// <param name="DisplayName">Display name recorded on the Academy Identity profile.</param>
/// <param name="AccountStatus">Current lifecycle status of the Academy Account.</param>
/// <param name="MembershipId">Identifier of the account's Academy membership, if present.</param>
/// <param name="MembershipStatus">Current lifecycle status of the Academy membership, if present.</param>
/// <param name="MfaEnabled">Indicates whether TOTP multi-factor authentication is enabled.</param>
/// <param name="RoleCodes">Effective active role codes assigned to the account inside the Academy.</param>
/// <param name="Permissions">Effective active permission codes granted through the account's roles.</param>
public sealed record AcademyCurrentAccountDto(
    Guid AcademyId,
    Guid AccountId,
    Guid IdentityUserId,
    string Email,
    string? DisplayName,
    AcademyAccountStatus AccountStatus,
    Guid? MembershipId,
    AcademyMembershipStatus? MembershipStatus,
    bool MfaEnabled,
    IReadOnlyList<string>? RoleCodes = null,
    IReadOnlyList<string>? Permissions = null);
