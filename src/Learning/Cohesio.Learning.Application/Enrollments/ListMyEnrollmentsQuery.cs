using System;
using System.Collections.Generic;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.Learning.Application.Dtos;

namespace Cohesio.Learning.Application.Enrollments;

/// <summary>Lists all enrollments owned by the currently authenticated Academy learner.</summary>
public sealed record ListMyEnrollmentsQuery(Guid AcademyId) : IQuery<IReadOnlyList<EnrollmentDto>>;
