using System;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.IAM.Domain.Academy.Scopes;

namespace Cohesio.IAM.Application.Academy.RoleAssignments.Assign;

/// <summary>
/// Command assigning an Academy role to an Academy membership at an explicit Academy, Branch, or Resource scope.
/// </summary>
public sealed record AssignAcademyRoleCommand(
    Guid AcademyId,
    Guid MembershipId,
    Guid RoleId,
    AcademyScopeType ScopeType,
    Guid ScopeId,
    DateTimeOffset? EffectiveFromUtc = null,
    DateTimeOffset? EffectiveUntilUtc = null,
    Guid? AssigningMembershipId = null,
    bool ActivateImmediately = true) : ICommand<Guid>;
