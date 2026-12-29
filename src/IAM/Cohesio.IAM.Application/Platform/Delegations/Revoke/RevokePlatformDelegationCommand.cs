using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Platform.Delegations.Revoke;

public sealed record RevokePlatformDelegationCommand(
    Guid DelegationId,
    Guid? RevokedByOperatorId = null,
    string? Reason = null) : ICommand;
