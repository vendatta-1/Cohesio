using System;
using System.Collections.Generic;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Platform.RoleAssignments.ListByOperator;

public sealed record ListOperatorRoleAssignmentsQuery(Guid OperatorId) : IQuery<IReadOnlyList<PlatformRoleAssignmentDto>>;
