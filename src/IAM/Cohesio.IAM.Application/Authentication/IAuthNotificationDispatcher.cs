using System.Threading;
using System.Threading.Tasks;

namespace Cohesio.IAM.Application.Authentication;

/// <summary>
/// Port used by IAM authentication services to hand off password-reset tokens, email-verification tokens,
/// and security alerts to the application's notification or email delivery mechanism.
/// </summary>
public interface IAuthNotificationDispatcher
{
    /// <summary>
    /// Dispatches an authentication security notification asynchronously.
    /// </summary>
    /// <param name="message">Structured security notification payload.</param>
    /// <param name="cancellationToken">Cancellation token for the asynchronous operation.</param>
    Task DispatchAsync(AuthNotificationMessage message, CancellationToken cancellationToken = default);
}
