using System.Threading;
using System.Threading.Tasks;

namespace Cohesio.BuildingBlocks.Application.Abstractions.Email;

/// <summary>
/// Infrastructure port for sending transactional emails (email confirmation, password reset, security alerts, invitations).
/// </summary>
public interface IEmailSender
{
    /// <summary>Sends <paramref name="message"/> asynchronously via the configured email transport.</summary>
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
}
