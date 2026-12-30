namespace Cohesio.Learning.Domain;

/// <summary>Lifecycle status of a learner's <see cref="Enrollment"/> in a Cohort.</summary>
public enum EnrollmentStatus
{
    Active = 0,
    Completed = 1,
    Withdrawn = 2
}
