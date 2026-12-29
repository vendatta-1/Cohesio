using System;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.IAM.Domain.Tenant.Scopes;

namespace Cohesio.IAM.Application.Tenant.Delegations.Create;

public sealed record CreateTenantDelegationCommand(
    Guid TenantId,
    Guid GrantingMembershipId,
    Guid DelegateMembershipId,
    Guid AllowedRoleId,
    TenantScopeType ScopeType,
    Guid ScopeId,
    DateTimeOffset? EffectiveFromUtc = null,
    DateTimeOffset? EffectiveUntilUtc = null,
    bool ActivateImmediately = true) : ICommand<Guid>;
