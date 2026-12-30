using System;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.Learning.Application.Dtos;
using Cohesio.Learning.Domain;

namespace Cohesio.Learning.Application.Progress;

/// <summary>Updates a learner's progress on one lesson and recomputes enrollment completion percentage.</summary>
public sealed record UpdateLessonProgressCommand(
    Guid AcademyId,
    Guid EnrollmentId,
    Guid LessonId,
    LessonProgressStatus Status,
    int? LastPositionSeconds) : ICommand<LessonProgressUpdateResultDto>;
