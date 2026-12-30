using Cohesio.IAM.Application.Authentication;

namespace Cohesio.IAM.Presentation.Authentication;

/// <summary>Request payload for generating a server-side OAuth CSRF <c>state</c> nonce.</summary>
/// <param name="Provider">External authentication provider (<c>Google</c> or <c>GitHub</c>).</param>
public sealed record CreateOAuthStateRequest(ExternalAuthProvider Provider);
