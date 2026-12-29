using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Platform.Roles.Create;

public sealed record CreatePlatformRoleCommand(
    string Code,
    string Name,
    string Description,
    bool IsSystemDefined = false) : ICommand<Guid>;
