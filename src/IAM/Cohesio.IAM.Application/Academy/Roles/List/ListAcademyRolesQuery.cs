using System;
using System.Collections.Generic;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Academy.Roles.List;

/// <summary>Lists all Academy-local roles inside the target Academy.</summary>
public sealed record ListAcademyRolesQuery(Guid AcademyId) : IQuery<IReadOnlyList<AcademyRoleDto>>;
