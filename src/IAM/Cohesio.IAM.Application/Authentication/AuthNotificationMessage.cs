using System;
using Cohesio.BuildingBlocks.Domain.Enums;

namespace Cohesio.IAM.Application.Authentication;

/// <summary>
/// Outbound security notification payload dispatched to the host notification channel so raw security tokens
/// are never returned directly inside public HTTP responses.
/// </summary>
/// <param name="IdentityContext">Identity context (<c>Platform</c>, <c>Tenant</c>, or <c>Academy</c>) that originated the notification.</param>
/// <param name="Type">Category of security notification.</param>
/// <param name="RecipientEmail">Destination email address.</param>
/// <param name="Token">Optional single-use verification or password-reset token.</param>
/// <param name="ExpiresAtUtc">Optional UTC expiration timestamp of the token.</param>
/// <param name="ContextId">Optional Academy or Tenant context identifier.</param>
public sealed record AuthNotificationMessage(
    IdentityContext IdentityContext,
    AuthNotificationType Type,
    string RecipientEmail,
    string? Token,
    DateTimeOffset? ExpiresAtUtc,
    Guid? ContextId);
