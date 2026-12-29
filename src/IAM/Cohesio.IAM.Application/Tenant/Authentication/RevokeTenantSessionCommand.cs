using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Tenant.Authentication;

/// <summary>
/// Command to revoke a specific authentication session belonging to the authenticated Tenant Account.
/// </summary>
/// <param name="SessionId">Identifier of the session to revoke.</param>
public sealed record RevokeTenantSessionCommand(Guid SessionId) : ICommand;
