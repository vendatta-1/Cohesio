using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.IAM.Application.Authentication;

namespace Cohesio.IAM.Application.Platform.Authentication;

/// <summary>
/// Command to begin TOTP MFA enrollment for the currently authenticated Platform Operator.
/// </summary>
public sealed record BeginPlatformMfaEnrollmentCommand : ICommand<MfaEnrollmentDto>;
