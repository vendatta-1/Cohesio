using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.People.Application.Profiles;

/// <summary>Creates or updates the <see cref="Domain.InstructorProfile"/> for a <see cref="Domain.Person"/>.</summary>
public sealed record UpsertInstructorProfileCommand(
    Guid AcademyId,
    Guid PersonId,
    string? Headline,
    string? Biography,
    string? Qualifications,
    string? AreasOfExpertise) : ICommand<Guid>;
