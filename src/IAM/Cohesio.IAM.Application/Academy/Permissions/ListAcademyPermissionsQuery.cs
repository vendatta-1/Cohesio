using System;
using System.Collections.Generic;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Academy.Permissions;

/// <summary>Lists all registered Academy IAM and LMS module permissions.</summary>
public sealed record ListAcademyPermissionsQuery(Guid AcademyId) : IQuery<IReadOnlyList<AcademyPermissionDto>>;
