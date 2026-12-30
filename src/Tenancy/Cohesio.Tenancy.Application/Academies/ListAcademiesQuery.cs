using System;
using System.Collections.Generic;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.Tenancy.Application.Academies;

/// <summary>Query to list Academies optionally filtered by Tenant.</summary>
public sealed record ListAcademiesQuery(Guid? TenantId = null) : IQuery<IReadOnlyList<AcademyDto>>;
