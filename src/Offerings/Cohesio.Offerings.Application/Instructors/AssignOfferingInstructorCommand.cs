using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.Offerings.Application.Instructors;

/// <summary>Assigns an active Academy Instructor to a <see cref="Domain.CourseOffering"/>.</summary>
public sealed record AssignOfferingInstructorCommand(
    Guid AcademyId,
    Guid OfferingId,
    Guid InstructorPersonId,
    string? RoleLabel) : ICommand<Guid>;
