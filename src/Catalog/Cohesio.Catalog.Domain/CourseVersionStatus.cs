namespace Cohesio.Catalog.Domain;

/// <summary>Immutability lifecycle state of a <see cref="CourseVersion"/>.</summary>
public enum CourseVersionStatus
{
    Draft = 0,
    Published = 1,
    Archived = 2
}
