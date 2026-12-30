namespace Cohesio.Offerings.Domain;

/// <summary>Lifecycle status of a <see cref="CourseOffering"/> or <see cref="Cohort"/>.</summary>
public enum OfferingStatus
{
    Draft = 0,
    Published = 1,
    Closed = 2,
    Archived = 3
}
