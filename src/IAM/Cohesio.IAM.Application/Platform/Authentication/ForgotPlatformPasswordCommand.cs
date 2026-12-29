using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Platform.Authentication;

/// <summary>
/// Command to initiate Platform Operator password recovery without revealing whether the email exists.
/// </summary>
/// <param name="Email">Email address to send a single-use password reset token to if an eligible operator exists.</param>
public sealed record ForgotPlatformPasswordCommand(string Email) : ICommand;
