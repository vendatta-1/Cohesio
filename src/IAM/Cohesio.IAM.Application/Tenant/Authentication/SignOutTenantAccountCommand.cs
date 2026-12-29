using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Tenant.Authentication;

/// <summary>
/// Command to sign out the currently authenticated Tenant Account by revoking one or all active sessions.
/// </summary>
/// <param name="SessionId">Optional specific session identifier to revoke.</param>
/// <param name="RevokeAllSessions">True to revoke all active sessions belonging to the authenticated Tenant Account.</param>
public sealed record SignOutTenantAccountCommand(
    Guid? SessionId = null,
    bool RevokeAllSessions = false) : ICommand;
