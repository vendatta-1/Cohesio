using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Platform.Operators.Deactivate;

public sealed record DeactivatePlatformOperatorCommand(Guid OperatorId) : ICommand;
