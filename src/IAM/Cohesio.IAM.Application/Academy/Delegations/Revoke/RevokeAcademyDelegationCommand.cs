using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Academy.Delegations.Revoke;

/// <summary>Command permanently revoking an <see cref="Cohesio.IAM.Domain.Academy.Delegations.AcademyAuthorizationDelegation"/>.</summary>
public sealed record RevokeAcademyDelegationCommand(Guid AcademyId, Guid DelegationId, string? Reason = null) : ICommand;
