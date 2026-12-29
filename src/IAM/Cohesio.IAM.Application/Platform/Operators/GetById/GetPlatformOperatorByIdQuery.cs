using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Platform.Operators.GetById;

public sealed record GetPlatformOperatorByIdQuery(Guid OperatorId) : IQuery<PlatformOperatorDto>;
