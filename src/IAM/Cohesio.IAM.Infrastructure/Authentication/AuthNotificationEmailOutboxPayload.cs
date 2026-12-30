using System;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.IAM.Application.Authentication;

namespace Cohesio.IAM.Infrastructure.Authentication;

/// <summary>
/// Versioned Outbox payload contract for IAM authentication email notifications
/// (<c>EmailVerification</c>, <c>PasswordReset</c>, and <c>SecurityAlert</c>).
/// </summary>
public sealed record AuthNotificationEmailOutboxPayload(
    IdentityContext IdentityContext,
    AuthNotificationType Type,
    string RecipientEmail,
    string? Token,
    DateTimeOffset? ExpiresAtUtc,
    Guid? ContextId)
{
    /// <summary>Stable Outbox contract type identifier.</summary>
    public const string MessageType = "iam.auth.notification.v1";

    /// <summary>Current Outbox contract schema version.</summary>
    public const int SchemaVersion = 1;
}
