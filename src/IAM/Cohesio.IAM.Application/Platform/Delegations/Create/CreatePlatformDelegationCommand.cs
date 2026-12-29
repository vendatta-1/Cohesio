using System;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.IAM.Domain.Platform.Scopes;

namespace Cohesio.IAM.Application.Platform.Delegations.Create;

public sealed record CreatePlatformDelegationCommand(
    Guid DelegatorOperatorId,
    Guid DelegateOperatorId,
    Guid AllowedRoleId,
    PlatformScopeType ScopeType,
    Guid? ScopeId,
    DateTimeOffset? EffectiveFromUtc = null,
    DateTimeOffset? EffectiveUntilUtc = null,
    bool ActivateImmediately = true) : ICommand<Guid>;
