using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Academy.Roles.GetById;

/// <summary>Query retrieving an Academy-local <see cref="AcademyRoleDto"/> by identifier.</summary>
public sealed record GetAcademyRoleByIdQuery(Guid AcademyId, Guid RoleId) : IQuery<AcademyRoleDto>;
