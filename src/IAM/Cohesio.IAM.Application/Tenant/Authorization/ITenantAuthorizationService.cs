using System.Threading;
using System.Threading.Tasks;

namespace Cohesio.IAM.Application.Tenant.Authorization;

/// <summary>
/// Server-side fail-closed Tenant Administration IAM authorization evaluator.
/// </summary>
public interface ITenantAuthorizationService
{
    Task<TenantAuthorizationDecision> AuthorizeAsync(
        TenantAuthorizationRequest request,
        CancellationToken cancellationToken = default);
}
