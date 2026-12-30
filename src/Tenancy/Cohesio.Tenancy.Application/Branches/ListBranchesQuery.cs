using System;
using System.Collections.Generic;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.Tenancy.Application.Branches;

/// <summary>Query to list Branches belonging to an Academy.</summary>
public sealed record ListBranchesQuery(Guid AcademyId) : IQuery<IReadOnlyList<BranchDto>>;
