using System;
using Cohesio.BuildingBlocks.Application.Results;

namespace Cohesio.Offerings.Application.Errors;

/// <summary>Standardized Result error factories for Course Offerings use cases.</summary>
public static class OfferingsErrors
{
    public static Error ActorRequired() =>
        Error.Unauthorized(new OfferingsErrorCode("Offerings.ActorRequired"), "An authenticated Academy actor is required.");

    public static Error InvalidBranch(Guid branchId) =>
        Error.Validation(new OfferingsErrorCode("Offerings.InvalidBranch"), $"Branch '{branchId}' does not belong to this Academy or is archived.");

    public static Error AvailabilityAlreadyExists() =>
        Error.Conflict(new OfferingsErrorCode("Offerings.AvailabilityAlreadyExists"), "A branch availability record already exists for this branch and course.");

    public static Error AvailabilityNotFound(Guid id) =>
        Error.NotFound(new OfferingsErrorCode("Offerings.AvailabilityNotFound"), $"Branch availability '{id}' was not found.");

    public static Error BranchNotApprovedForCourse() =>
        Error.Forbidden(new OfferingsErrorCode("Offerings.BranchNotApprovedForCourse"), "The branch is not approved to offer this course.");

    public static Error CourseVersionNotPublished(Guid versionId) =>
        Error.Validation(new OfferingsErrorCode("Offerings.CourseVersionNotPublished"), $"CourseVersion '{versionId}' is not a Published version of the specified course.");

    public static Error OfferingNotFound(Guid id) =>
        Error.NotFound(new OfferingsErrorCode("Offerings.OfferingNotFound"), $"Course offering '{id}' was not found.");

    public static Error OfferingAlreadyPublished() =>
        Error.Conflict(new OfferingsErrorCode("Offerings.OfferingAlreadyPublished"), "Only Draft offerings can be published.");

    public static Error InstructorNotActive(Guid personId) =>
        Error.Validation(new OfferingsErrorCode("Offerings.InstructorNotActive"), $"Person '{personId}' does not have an active Instructor profile in this Academy.");

    public static Error InstructorAlreadyAssigned() =>
        Error.Conflict(new OfferingsErrorCode("Offerings.InstructorAlreadyAssigned"), "This instructor is already assigned to the offering.");

    public static Error CohortNotFound(Guid id) =>
        Error.NotFound(new OfferingsErrorCode("Offerings.CohortNotFound"), $"Cohort '{id}' was not found.");

    public static Error CohortAlreadyPublished() =>
        Error.Conflict(new OfferingsErrorCode("Offerings.CohortAlreadyPublished"), "Only Draft cohorts can be published.");
}
