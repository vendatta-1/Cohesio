using System;

namespace Cohesio.People.Application.Dtos;

/// <summary>Full enriched projection of a Person including Student/Instructor profile fields and linked Academy account.</summary>
public sealed record PersonDetailDto(
    PersonDto Person,
    bool HasStudentProfile,
    string? StudentEducationLevel,
    string? StudentBio,
    bool HasInstructorProfile,
    string? InstructorHeadline,
    string? InstructorBiography,
    string? InstructorQualifications,
    string? InstructorAreasOfExpertise,
    Guid? LinkedAcademyAccountId);
