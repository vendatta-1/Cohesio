namespace Cohesio.IAM.Presentation.Shared;

/// <summary>
/// Request payload for explicit revocation action endpoints that accept an optional operator-supplied reason.
/// </summary>
/// <param name="Reason">Optional human-readable audit explanation for revoking the resource.</param>
public sealed record RevokeReasonRequest(string? Reason = null);
