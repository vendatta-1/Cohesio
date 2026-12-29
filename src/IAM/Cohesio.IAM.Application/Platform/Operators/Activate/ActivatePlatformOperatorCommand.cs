using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Platform.Operators.Activate;

public sealed record ActivatePlatformOperatorCommand(Guid OperatorId) : ICommand;
