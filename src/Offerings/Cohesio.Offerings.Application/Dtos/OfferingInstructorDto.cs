using System;
using Cohesio.Offerings.Domain;

namespace Cohesio.Offerings.Application.Dtos;

/// <summary>Read model projecting an <see cref="OfferingInstructorAssignment"/>.</summary>
public sealed record OfferingInstructorDto(
    Guid Id,
    Guid CourseOfferingId,
    Guid InstructorPersonId,
    string RoleLabel,
    bool IsActive)
{
    /// <summary>Maps a domain <see cref="OfferingInstructorAssignment"/> into a DTO.</summary>
    public static OfferingInstructorDto FromEntity(OfferingInstructorAssignment a) =>
        new(a.Id, a.CourseOfferingId, a.InstructorPersonId, a.RoleLabel, a.IsActive);
}
