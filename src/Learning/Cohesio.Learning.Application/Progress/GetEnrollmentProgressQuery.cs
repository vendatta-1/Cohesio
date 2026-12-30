using System;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.Learning.Application.Dtos;

namespace Cohesio.Learning.Application.Progress;

/// <summary>Retrieves detailed per-lesson progress for an enrollment belonging to the caller.</summary>
public sealed record GetEnrollmentProgressQuery(Guid AcademyId, Guid EnrollmentId) : IQuery<EnrollmentProgressDto>;
