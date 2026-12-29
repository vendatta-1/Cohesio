using System;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.IAM.Domain.Platform.Scopes;

namespace Cohesio.IAM.Application.Platform.RoleAssignments.Assign;

public sealed record AssignPlatformRoleCommand(
    Guid TargetOperatorId,
    Guid RoleId,
    PlatformScopeType ScopeType,
    Guid? ScopeId,
    DateTimeOffset? EffectiveFromUtc = null,
    DateTimeOffset? EffectiveUntilUtc = null,
    Guid? AssigningOperatorId = null,
    bool ActivateImmediately = true) : ICommand<Guid>;
