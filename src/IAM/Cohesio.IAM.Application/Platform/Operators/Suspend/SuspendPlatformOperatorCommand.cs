using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Platform.Operators.Suspend;

public sealed record SuspendPlatformOperatorCommand(Guid OperatorId) : ICommand;
