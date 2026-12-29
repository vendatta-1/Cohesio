using Cohesio.IAM.Domain.Platform.Operators;
using Cohesio.IAM.Domain.Platform.Scopes;

namespace Cohesio.IAM.Application.Platform.Authorization;

public sealed record PlatformAuthorizationRequest(
    PlatformOperatorId OperatorId,
    string PermissionCode,
    PlatformScope TargetScope,
    bool AllowPlatformWideInheritance = false);
