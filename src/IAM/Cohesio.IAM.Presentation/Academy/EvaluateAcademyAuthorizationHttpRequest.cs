using System;
using Cohesio.IAM.Domain.Academy.Scopes;

namespace Cohesio.IAM.Presentation.Academy;

/// <summary>Request payload for server-side Academy IAM authorization evaluation across Academy, Branch, or Resource scopes.</summary>
public sealed record EvaluateAcademyAuthorizationHttpRequest(
    Guid AccountId,
    Guid MembershipId,
    string PermissionCode,
    AcademyScopeType ScopeType,
    Guid ScopeId,
    bool AllowAcademyWideInheritance = false);
