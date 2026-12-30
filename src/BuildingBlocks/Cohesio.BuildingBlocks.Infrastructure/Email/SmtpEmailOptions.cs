namespace Cohesio.BuildingBlocks.Infrastructure.Email;

/// <summary>
/// Configuration options for the transactional SMTP <see cref="SmtpEmailSender"/>.
/// Supports local unauthenticated Mailpit (<c>localhost:1025</c>) as well as authenticated TLS SMTP servers.
/// </summary>
public sealed class SmtpEmailOptions
{
    /// <summary>Configuration section path.</summary>
    public const string SectionName = "Cohesio:Email";

    /// <summary>Gets or sets whether outbound SMTP email transmission is active.</summary>
    public bool Enabled { get; set; }

    /// <summary>Gets or sets the SMTP server hostname.</summary>
    public string Host { get; set; } = "localhost";

    /// <summary>Gets or sets the SMTP server port (1025 for Mailpit, 587 for STARTTLS).</summary>
    public int Port { get; set; } = 1025;

    /// <summary>Gets or sets whether TLS/SSL is enabled for SMTP delivery.</summary>
    public bool UseSsl { get; set; }

    /// <summary>Gets or sets the optional SMTP authentication username.</summary>
    public string? Username { get; set; }

    /// <summary>Gets or sets the optional SMTP authentication password.</summary>
    public string? Password { get; set; }

    /// <summary>Gets or sets the sender email address.</summary>
    public string FromAddress { get; set; } = "no-reply@cohesio.local";

    /// <summary>Gets or sets the sender display name.</summary>
    public string FromName { get; set; } = "Cohesio";

    /// <summary>Gets or sets the SMTP send timeout in milliseconds.</summary>
    public int TimeoutMilliseconds { get; set; } = 10_000;
}
