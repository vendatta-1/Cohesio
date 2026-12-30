using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Platform.Authentication;

/// <summary>Command requesting a fresh single-use email confirmation token for an unconfirmed Platform Operator.</summary>
public sealed record ResendPlatformEmailVerificationCommand(string Email) : ICommand;
