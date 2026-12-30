using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.People.Application.Profiles;

/// <summary>Creates or updates the <see cref="Domain.StudentProfile"/> for a <see cref="Domain.Person"/>.</summary>
public sealed record UpsertStudentProfileCommand(
    Guid AcademyId,
    Guid PersonId,
    string? EducationLevel,
    string? Bio) : ICommand<Guid>;
