using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Platform.Roles.Reactivate;

public sealed record ReactivatePlatformRoleCommand(Guid RoleId) : ICommand;
