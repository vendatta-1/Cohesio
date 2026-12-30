using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Platform.Authentication;

/// <summary>
/// Authenticated Platform admin command to atomically provision a new Platform Operator
/// with ASP.NET Core Identity credentials (<c>PlatformIdentityUser</c>) and a linked domain <c>PlatformOperator</c>.
/// The initial password is redacted from <see cref="ToString"/> output.
/// </summary>
/// <param name="Email">Unique operator email address.</param>
/// <param name="DisplayName">Human-readable operator display name.</param>
/// <param name="InitialPassword">Initial password meeting Platform complexity rules (≥12 chars).</param>
/// <param name="ActivateImmediately">Whether to activate the operator immediately upon provisioning (when email confirmation is not required).</param>
/// <param name="RequireEmailConfirmation">When <c>true</c>, creates the operator as PendingActivation and queues a welcome verification email.</param>
public sealed record ProvisionPlatformOperatorCommand(
    string Email,
    string DisplayName,
    string InitialPassword,
    bool ActivateImmediately = true,
    bool RequireEmailConfirmation = true) : ICommand<Guid>
{
    /// <summary>Returns a redacted representation safe for logs and diagnostics.</summary>
    public override string ToString() =>
        $"{nameof(ProvisionPlatformOperatorCommand)} {{ Email = {Email}, DisplayName = {DisplayName}, InitialPassword = [REDACTED], ActivateImmediately = {ActivateImmediately}, RequireEmailConfirmation = {RequireEmailConfirmation} }}";
}
