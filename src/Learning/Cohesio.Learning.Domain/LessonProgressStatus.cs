namespace Cohesio.Learning.Domain;

/// <summary>Completion state of an individual lesson inside an <see cref="Enrollment"/>.</summary>
public enum LessonProgressStatus
{
    NotStarted = 0,
    InProgress = 1,
    Completed = 2
}
