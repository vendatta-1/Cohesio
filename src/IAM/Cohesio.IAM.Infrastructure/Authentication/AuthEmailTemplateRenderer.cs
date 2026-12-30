using System;
using System.Net;
using Cohesio.BuildingBlocks.Application.Abstractions.Email;
using Cohesio.IAM.Application.Authentication;
using Microsoft.Extensions.Options;

namespace Cohesio.IAM.Infrastructure.Authentication;

/// <summary>
/// Renders safe, HTML-encoded transactional emails (with plain-text fallback) for Cohesio IAM
/// email verification, password reset, and refresh-token replay security alerts.
/// </summary>
public sealed class AuthEmailTemplateRenderer(IOptions<AuthEmailOptions> options)
{
    /// <summary>Builds a complete <see cref="EmailMessage"/> for <paramref name="payload"/>.</summary>
    public EmailMessage Render(AuthNotificationEmailOutboxPayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        var baseUrl = options.Value.FrontendBaseUrl.TrimEnd('/');
        var contextLabel = payload.IdentityContext.ToString();
        var contextParam = payload.IdentityContext.ToString().ToLowerInvariant();
        var academyQuery = payload.ContextId.HasValue ? $"&academyId={payload.ContextId.Value:D}" : string.Empty;
        var academyQueryHtml = payload.ContextId.HasValue ? $"&amp;academyId={payload.ContextId.Value:D}" : string.Empty;
        var encodedToken = WebUtility.HtmlEncode(payload.Token ?? string.Empty);
        var urlToken = Uri.EscapeDataString(payload.Token ?? string.Empty);
        var expiryNote = payload.ExpiresAtUtc.HasValue
            ? $"This token expires at {payload.ExpiresAtUtc.Value:yyyy-MM-dd HH:mm:ss} UTC."
            : "This link is single-use.";

        return payload.Type switch
        {
            AuthNotificationType.EmailVerification => new EmailMessage(
                To: payload.RecipientEmail,
                Subject: $"Welcome to Cohesio ({contextLabel}) — Confirm your email address",
                HtmlBody: $"""
                    <h2>Welcome to Cohesio {contextLabel}</h2>
                    <p>Your account has been created. Please confirm your email address using the link or single-use verification token below to activate your account and sign in:</p>
                    <p><a href="{baseUrl}/verify-email?context={contextParam}&amp;email={Uri.EscapeDataString(payload.RecipientEmail)}&amp;token={urlToken}{academyQueryHtml}">Verify Email Address</a></p>
                    <p><strong>Verification Token:</strong> <code>{encodedToken}</code></p>
                    <p>{WebUtility.HtmlEncode(expiryNote)}</p>
                    """,
                PlainTextBody: $"""
                    Welcome to Cohesio {contextLabel}

                    Your account has been created. Confirm your email address to activate your account and sign in:

                    Verification token: {payload.Token}
                    Link: {baseUrl}/verify-email?context={contextParam}&email={Uri.EscapeDataString(payload.RecipientEmail)}&token={urlToken}{academyQuery}
                    {expiryNote}
                    """),

            AuthNotificationType.PasswordReset => new EmailMessage(
                To: payload.RecipientEmail,
                Subject: $"[Cohesio {contextLabel}] Password reset request",
                HtmlBody: $"""
                    <h2>Reset your Cohesio {contextLabel} password</h2>
                    <p>A password reset was requested for your account. If you did not request this, you can safely ignore this email.</p>
                    <p><a href="{baseUrl}/reset-password?token={urlToken}">Reset Password</a></p>
                    <p><strong>Single-Use Reset Token:</strong> <code>{encodedToken}</code></p>
                    <p>{WebUtility.HtmlEncode(expiryNote)}</p>
                    """,
                PlainTextBody: $"""
                    Reset your Cohesio {contextLabel} password

                    Single-use reset token: {payload.Token}
                    Link: {baseUrl}/reset-password?token={urlToken}
                    {expiryNote}
                    """),

            AuthNotificationType.SecurityAlert => new EmailMessage(
                To: payload.RecipientEmail,
                Subject: $"[Cohesio {contextLabel}] Security alert: suspicious session activity detected",
                HtmlBody: $"""
                    <h2>Security Alert ({contextLabel})</h2>
                    <p>Cohesio detected a refresh-token replay attempt on your account and immediately revoked the affected session family.</p>
                    <p>If this was not you, please change your password immediately and review your active sessions.</p>
                    """,
                PlainTextBody: $"""
                    Security Alert ({contextLabel})

                    Cohesio detected a refresh-token replay attempt on your account and immediately revoked the affected session family.
                    If this was not you, please change your password immediately and review your active sessions.
                    """),

            _ => new EmailMessage(
                To: payload.RecipientEmail,
                Subject: $"[Cohesio {contextLabel}] Security notification",
                HtmlBody: $"<p>You have a new Cohesio {contextLabel} authentication notification.</p>",
                PlainTextBody: $"You have a new Cohesio {contextLabel} authentication notification.")
        };
    }
}
