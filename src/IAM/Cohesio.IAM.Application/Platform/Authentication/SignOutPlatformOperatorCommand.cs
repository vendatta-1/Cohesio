using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Platform.Authentication;

/// <summary>
/// Command to sign out the currently authenticated Platform Operator by revoking one or all active sessions.
/// </summary>
/// <param name="SessionId">Optional specific session identifier to revoke; omitted to revoke all sessions when <paramref name="RevokeAllSessions"/> is true.</param>
/// <param name="RevokeAllSessions">True to revoke every active session belonging to the authenticated Platform Operator.</param>
public sealed record SignOutPlatformOperatorCommand(
    Guid? SessionId = null,
    bool RevokeAllSessions = false) : ICommand;
