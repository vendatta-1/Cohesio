using System;
using System.Collections.Generic;
using Cohesio.IAM.Application.Tenant.Memberships;
using Cohesio.IAM.Domain.Tenant.Accounts;

namespace Cohesio.IAM.Application.Tenant.Authentication;

/// <summary>
/// Safe identity and membership summary returned by <c>GET /api/v1/tenant-iam/auth/me</c> and <c>GET /api/v1/tenant-iam/me</c>.
/// Excludes all credentials, password hashes, MFA secrets, and tokens.
/// </summary>
/// <param name="AccountId">Domain identifier of the authenticated Tenant Account.</param>
/// <param name="IdentityUserId">Linked Tenant ASP.NET Core Identity user identifier.</param>
/// <param name="Email">Account email address from the isolated Tenant Identity store.</param>
/// <param name="Status">Current domain lifecycle status of the Tenant Account.</param>
/// <param name="MfaEnabled">Indicates whether TOTP multi-factor authentication is enabled.</param>
/// <param name="Memberships">All Tenant memberships owned by this account.</param>
public sealed record TenantCurrentAccountDto(
    Guid AccountId,
    Guid IdentityUserId,
    string Email,
    TenantAccountStatus Status,
    bool MfaEnabled,
    IReadOnlyCollection<TenantMembershipDto> Memberships);
