using System;
using Cohesio.BuildingBlocks.Application.Results;

namespace Cohesio.Catalog.Application.Errors;

/// <summary>Standardized Result error factories for Catalog &amp; Curriculum use cases.</summary>
public static class CatalogErrors
{
    public static Error ActorRequired() =>
        Error.Unauthorized(new CatalogErrorCode("Catalog.ActorRequired"), "An authenticated Academy actor is required.");

    public static Error CategorySlugConflict(string slug) =>
        Error.Conflict(new CatalogErrorCode("Catalog.CategorySlugConflict"), $"Category slug '{slug}' already exists in this Academy.");

    public static Error CourseSlugConflict(string slug) =>
        Error.Conflict(new CatalogErrorCode("Catalog.CourseSlugConflict"), $"Course slug '{slug}' already exists in this Academy.");

    public static Error CourseNotFound(Guid id) =>
        Error.NotFound(new CatalogErrorCode("Catalog.CourseNotFound"), $"Course '{id}' was not found in this Academy.");

    public static Error PublicCourseNotFound(string slug) =>
        Error.NotFound(new CatalogErrorCode("Catalog.PublicCourseNotFound"), $"Published public course '{slug}' was not found.");

    public static Error VersionNotFound(Guid id) =>
        Error.NotFound(new CatalogErrorCode("Catalog.VersionNotFound"), $"Course version '{id}' was not found.");

    public static Error VersionImmutable() =>
        Error.Conflict(new CatalogErrorCode("Catalog.VersionImmutable"), "Published or Archived CourseVersions are immutable. Create a new draft version instead.");

    public static Error VersionEmptyForPublish() =>
        Error.Validation(new CatalogErrorCode("Catalog.VersionEmptyForPublish"), "A CourseVersion must contain at least one section and one lesson before publishing.");
}
