using System;
using System.Collections.Generic;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Academy.Memberships.List;

/// <summary>Lists all memberships inside the target Academy.</summary>
public sealed record ListAcademyMembershipsQuery(Guid AcademyId) : IQuery<IReadOnlyList<AcademyMembershipDto>>;
