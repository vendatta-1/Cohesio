using System;

namespace Cohesio.People.Application.Dtos;

/// <summary>Self-service response returned to an authenticated Academy user describing their linked Person and profiles.</summary>
public sealed record MyAcademyProfileDto(
    bool HasProfile,
    PersonDto? Person,
    string? StudentEducationLevel,
    string? StudentBio,
    string? InstructorHeadline,
    string? InstructorBiography);
