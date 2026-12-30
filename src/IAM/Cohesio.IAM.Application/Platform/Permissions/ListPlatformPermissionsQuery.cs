using System.Collections.Generic;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Platform.Permissions;

/// <summary>Lists all registered Platform IAM permissions.</summary>
public sealed record ListPlatformPermissionsQuery : IQuery<IReadOnlyList<PlatformPermissionDto>>;
