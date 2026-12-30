using System;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.People.Application.Dtos;

namespace Cohesio.People.Application.Self;

/// <summary>Creates or updates the authenticated Academy user's personal profile and optional student details.</summary>
public sealed record UpsertMyAcademyProfileCommand(
    Guid AcademyId,
    string FirstName,
    string LastName,
    string Email,
    string? Phone,
    string? AvatarUrl,
    string? EducationLevel,
    string? Bio) : ICommand<PersonDto>;
