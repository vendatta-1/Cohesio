using System;
using Cohesio.IAM.Domain.Platform.Scopes;

namespace Cohesio.IAM.Presentation.Platform;

/// <summary>
/// Request payload for server-side Platform IAM authorization evaluation.
/// </summary>
/// <param name="OperatorId">The Platform Operator being evaluated.</param>
/// <param name="PermissionCode">The required Platform permission code.</param>
/// <param name="ScopeType">The requested Platform, Tenant, Academy, or Resource scope type.</param>
/// <param name="ScopeId">The target scope identifier, or null when <paramref name="ScopeType"/> is Platform.</param>
/// <param name="AllowPlatformWideInheritance">Whether a Platform-wide assignment may cover a narrower target scope.</param>
public sealed record EvaluatePlatformAuthorizationHttpRequest(
    Guid OperatorId,
    string PermissionCode,
    PlatformScopeType ScopeType,
    Guid? ScopeId = null,
    bool AllowPlatformWideInheritance = false);
