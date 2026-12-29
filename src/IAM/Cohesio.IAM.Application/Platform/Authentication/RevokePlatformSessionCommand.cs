using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Platform.Authentication;

/// <summary>
/// Command to revoke a specific Platform authentication session belonging to the authenticated operator.
/// </summary>
/// <param name="SessionId">Identifier of the session to revoke.</param>
public sealed record RevokePlatformSessionCommand(Guid SessionId) : ICommand;
