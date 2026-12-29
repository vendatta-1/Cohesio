using System;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.IAM.Domain.Academy.Scopes;

namespace Cohesio.IAM.Application.Academy.Delegations.Create;

/// <summary>Command granting an Academy administrator bounded delegation to assign a role within an Academy or Branch scope.</summary>
public sealed record CreateAcademyDelegationCommand(
    Guid AcademyId,
    Guid DelegatorMembershipId,
    Guid DelegateMembershipId,
    Guid AllowedRoleId,
    AcademyScopeType ScopeType,
    Guid ScopeId,
    DateTimeOffset? EffectiveFromUtc = null,
    DateTimeOffset? EffectiveUntilUtc = null,
    bool ActivateImmediately = true) : ICommand<Guid>;
