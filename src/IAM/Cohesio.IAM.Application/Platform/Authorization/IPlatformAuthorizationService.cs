using System.Threading;
using System.Threading.Tasks;

namespace Cohesio.IAM.Application.Platform.Authorization;

/// <summary>
/// Server-side fail-closed Platform IAM authorization evaluator.
/// </summary>
public interface IPlatformAuthorizationService
{
    Task<PlatformAuthorizationDecision> AuthorizeAsync(
        PlatformAuthorizationRequest request,
        CancellationToken cancellationToken = default);
}
