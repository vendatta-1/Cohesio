using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Platform.Operators.Reactivate;

public sealed record ReactivatePlatformOperatorCommand(Guid OperatorId) : ICommand;
