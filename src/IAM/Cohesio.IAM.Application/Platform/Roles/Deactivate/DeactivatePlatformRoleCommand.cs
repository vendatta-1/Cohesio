using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Platform.Roles.Deactivate;

public sealed record DeactivatePlatformRoleCommand(Guid RoleId) : ICommand;
