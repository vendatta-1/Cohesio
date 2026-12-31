using System;
using Cohesio.IAM.Domain.Academy.Accounts;
using Cohesio.IAM.Domain.Academy.Memberships;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>
/// Safe projection describing an Academy Administrator holding the protected <c>academy_admin</c> role.
/// </summary>
public sealed record AcademyAdministratorDto(
    Guid AccountId,
    Guid AcademyId,
    string Email,
    string? DisplayName,
    bool EmailConfirmed,
    AcademyAccountStatus AccountStatus,
    AcademyMembershipStatus? MembershipStatus,
    string RoleCode,
    string RoleName,
    DateTimeOffset AssignedAtUtc);
