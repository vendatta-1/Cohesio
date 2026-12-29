using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Platform.Operators.Create;

public sealed record CreatePlatformOperatorCommand(
    Guid IdentityUserId,
    string DisplayName) : ICommand<Guid>;
