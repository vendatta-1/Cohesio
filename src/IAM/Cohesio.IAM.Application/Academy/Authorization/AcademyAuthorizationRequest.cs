using System;
using Cohesio.IAM.Domain.Academy.Accounts;
using Cohesio.IAM.Domain.Academy.Memberships;
using Cohesio.IAM.Domain.Academy.Scopes;

namespace Cohesio.IAM.Application.Academy.Authorization;

/// <summary>
/// Input payload for server-side Academy IAM authorization evaluation across Academy, Branch, or Resource scopes.
/// </summary>
/// <param name="AcademyId">Trusted server-resolved Academy identifier.</param>
/// <param name="AccountId">Authenticated Academy account identifier.</param>
/// <param name="MembershipId">Academy membership identifier associated with the account.</param>
/// <param name="PermissionCode">Stable permission identifier required for the operation.</param>
/// <param name="TargetScope">Target Academy, Branch, or Resource scope being accessed.</param>
/// <param name="AllowAcademyWideInheritance">Whether an Academy-scoped role may satisfy a Branch/Resource check for this permission.</param>
public sealed record AcademyAuthorizationRequest(
    Guid AcademyId,
    AcademyAccountId AccountId,
    AcademyMembershipId MembershipId,
    string PermissionCode,
    AcademyScope TargetScope,
    bool AllowAcademyWideInheritance = false);
