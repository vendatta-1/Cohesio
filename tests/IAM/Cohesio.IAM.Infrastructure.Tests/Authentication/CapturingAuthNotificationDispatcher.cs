using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.IAM.Application.Authentication;

namespace Cohesio.IAM.Infrastructure.Tests.Authentication;

/// <summary>
/// In-memory test double for <see cref="IAuthNotificationDispatcher"/> that captures dispatched
/// password-reset and email-verification tokens for end-to-end authentication testing.
/// </summary>
internal sealed class CapturingAuthNotificationDispatcher : IAuthNotificationDispatcher
{
    private readonly List<AuthNotificationMessage> _messages = [];

    /// <summary>All authentication notifications dispatched during the test.</summary>
    public IReadOnlyList<AuthNotificationMessage> Messages => _messages;

    /// <inheritdoc />
    public Task DispatchAsync(AuthNotificationMessage message, CancellationToken cancellationToken = default)
    {
        _messages.Add(message);
        return Task.CompletedTask;
    }
}
