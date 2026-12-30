using System;
using System.Net;
using System.Net.Mail;
using System.Net.Mime;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Email;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Cohesio.BuildingBlocks.Infrastructure.Email;

/// <summary>
/// SMTP implementation of <see cref="IEmailSender"/> supporting both local Mailpit capture
/// and authenticated TLS production SMTP gateways with multipart plain-text + HTML bodies.
/// </summary>
public sealed class SmtpEmailSender(
    IOptions<SmtpEmailOptions> options,
    ILogger<SmtpEmailSender> logger) : IEmailSender
{
    /// <inheritdoc />
    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);

        var cfg = options.Value;
        if (!cfg.Enabled)
        {
            logger.LogInformation(
                "SMTP email delivery is disabled; skipped sending '{Subject}' to {Recipient}.",
                message.Subject,
                message.To);
            return;
        }

        using var mail = new MailMessage
        {
            From = new MailAddress(cfg.FromAddress, cfg.FromName, Encoding.UTF8),
            Subject = message.Subject,
            SubjectEncoding = Encoding.UTF8,
            Body = message.PlainTextBody,
            BodyEncoding = Encoding.UTF8,
            IsBodyHtml = false
        };

        mail.To.Add(new MailAddress(message.To));
        if (!string.IsNullOrWhiteSpace(message.ReplyTo))
            mail.ReplyToList.Add(new MailAddress(message.ReplyTo));

        if (!string.IsNullOrWhiteSpace(message.HtmlBody))
        {
            var htmlView = AlternateView.CreateAlternateViewFromString(
                message.HtmlBody,
                Encoding.UTF8,
                MediaTypeNames.Text.Html);
            mail.AlternateViews.Add(htmlView);
        }

        using var client = new SmtpClient(cfg.Host, cfg.Port)
        {
            EnableSsl = cfg.UseSsl,
            DeliveryMethod = SmtpDeliveryMethod.Network,
            Timeout = Math.Max(1000, cfg.TimeoutMilliseconds)
        };

        if (!string.IsNullOrWhiteSpace(cfg.Username))
        {
            client.UseDefaultCredentials = false;
            client.Credentials = new NetworkCredential(cfg.Username, cfg.Password ?? string.Empty);
        }

        await client.SendMailAsync(mail, cancellationToken);

        logger.LogInformation(
            "Sent transactional email '{Subject}' via SMTP ({Host}:{Port}) to {Recipient}.",
            message.Subject,
            cfg.Host,
            cfg.Port,
            message.To);
    }
}
