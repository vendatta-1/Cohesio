using System.Threading;
using System.Threading.Tasks;

namespace Cohesio.IAM.Application.Academy.Authorization;

/// <summary>
/// Server-side fail-closed Academy IAM authorization evaluator supporting Academy, Branch, and Resource scopes (ADR-0022 §5).
/// </summary>
public interface IAcademyAuthorizationService
{
    /// <summary>Evaluates whether the Academy account and membership are authorized for the requested permission and scope.</summary>
    Task<AcademyAuthorizationDecision> AuthorizeAsync(
        AcademyAuthorizationRequest request,
        CancellationToken cancellationToken = default);
}
