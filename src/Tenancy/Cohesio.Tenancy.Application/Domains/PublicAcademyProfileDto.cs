using System;

namespace Cohesio.Tenancy.Application.Domains;

/// <summary>
/// Public, non-sensitive Academy branding metadata used by white-label storefronts,
/// sign-in screens, and registration pages before a student or instructor authenticates.
/// </summary>
public sealed record PublicAcademyProfileDto(
    Guid AcademyId,
    string Name,
    string DisplayName,
    string? PrimaryHostname);
