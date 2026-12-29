using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Platform.Authentication;

/// <summary>
/// Query to retrieve safe profile and informational permission metadata for the currently authenticated Platform Operator.
/// </summary>
public sealed record GetCurrentPlatformOperatorQuery : IQuery<PlatformCurrentOperatorDto>;
