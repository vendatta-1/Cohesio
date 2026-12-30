namespace Cohesio.BuildingBlocks.Application.Abstractions.Email;

/// <summary>
/// Structured outbound email message payload delivered by <see cref="IEmailSender"/>.
/// </summary>
/// <param name="To">Destination email address.</param>
/// <param name="Subject">Email subject line.</param>
/// <param name="HtmlBody">Rich HTML email body.</param>
/// <param name="PlainTextBody">Plain-text fallback body for email clients without HTML rendering.</param>
/// <param name="ReplyTo">Optional Reply-To address.</param>
public sealed record EmailMessage(
    string To,
    string Subject,
    string HtmlBody,
    string PlainTextBody,
    string? ReplyTo = null);
