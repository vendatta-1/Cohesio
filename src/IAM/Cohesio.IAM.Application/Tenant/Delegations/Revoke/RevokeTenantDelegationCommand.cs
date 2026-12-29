using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Tenant.Delegations.Revoke;

/// <summary>Command permanently revoking a <see cref="Cohesio.IAM.Domain.Tenant.Delegations.TenantAuthorizationDelegation"/>.</summary>
public sealed record RevokeTenantDelegationCommand(Guid DelegationId, string? Reason = null) : ICommand;
