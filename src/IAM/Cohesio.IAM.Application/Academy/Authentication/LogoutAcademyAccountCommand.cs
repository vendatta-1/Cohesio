using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>
/// Command to log out the currently authenticated Academy account by revoking one or all active sessions.
/// </summary>
/// <param name="AcademyId">Trusted Academy context identifier.</param>
/// <param name="SessionId">Optional specific session identifier to revoke.</param>
/// <param name="RevokeAllSessions">True to revoke all active sessions for the authenticated account.</param>
public sealed record LogoutAcademyAccountCommand(
    Guid AcademyId,
    Guid? SessionId = null,
    bool RevokeAllSessions = false) : ICommand;
