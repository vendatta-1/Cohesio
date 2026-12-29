using System.Collections.Generic;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.IAM.Application.Authentication;

namespace Cohesio.IAM.Application.Platform.Authentication;

/// <summary>
/// Query to list safe authentication session metadata for the currently authenticated Platform Operator.
/// </summary>
public sealed record ListPlatformSessionsQuery : IQuery<IReadOnlyList<AuthSessionDto>>;
