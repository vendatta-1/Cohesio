using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Platform.Roles.GetById;

public sealed record GetPlatformRoleByIdQuery(Guid RoleId) : IQuery<PlatformRoleDto>;
