using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>
/// Command to revoke a specific authentication session belonging to the authenticated Academy account.
/// </summary>
/// <param name="AcademyId">Trusted Academy context identifier.</param>
/// <param name="SessionId">Identifier of the session to revoke.</param>
public sealed record RevokeAcademySessionCommand(
    Guid AcademyId,
    Guid SessionId) : ICommand;
