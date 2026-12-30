using System;
using Cohesio.BuildingBlocks.Application.Results;

namespace Cohesio.Learning.Application.Errors;

/// <summary>Standardized Result error factories for Learning &amp; Enrollment use cases.</summary>
public static class LearningErrors
{
    public static Error ActorRequired() =>
        Error.Unauthorized(new LearningErrorCode("Learning.ActorRequired"), "An authenticated Academy actor is required.");

    public static Error WrongAcademyContext() =>
        Error.Forbidden(new LearningErrorCode("Learning.WrongAcademyContext"), "Actor does not belong to the requested Academy.");

    public static Error CohortNotFound(Guid cohortId) =>
        Error.NotFound(new LearningErrorCode("Learning.CohortNotFound"), $"Cohort '{cohortId}' was not found.");

    public static Error CohortNotOpenForEnrollment(Guid cohortId) =>
        Error.Conflict(new LearningErrorCode("Learning.CohortNotOpen"), $"Cohort '{cohortId}' is not currently open for enrollment.");

    public static Error AlreadyEnrolled() =>
        Error.Conflict(new LearningErrorCode("Learning.AlreadyEnrolled"), "Learner already has an active enrollment in this cohort.");

    public static Error CohortAtCapacity(int capacity) =>
        Error.Conflict(new LearningErrorCode("Learning.CohortAtCapacity"), $"Cohort has reached its enrollment capacity limit of {capacity}.");

    public static Error EnrollmentNotFound(Guid id) =>
        Error.NotFound(new LearningErrorCode("Learning.EnrollmentNotFound"), $"Enrollment '{id}' was not found.");

    public static Error EnrollmentAccessDenied() =>
        Error.Forbidden(new LearningErrorCode("Learning.EnrollmentAccessDenied"), "You are not permitted to access or modify this enrollment.");

    public static Error EnrollmentWithdrawn() =>
        Error.Conflict(new LearningErrorCode("Learning.EnrollmentWithdrawn"), "Cannot update progress on a withdrawn enrollment.");

    public static Error LessonNotInCourseVersion(Guid lessonId) =>
        Error.Validation(new LearningErrorCode("Learning.LessonNotInCourseVersion"), $"Lesson '{lessonId}' does not belong to this enrollment's pinned CourseVersion.");
}
