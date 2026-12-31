namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>
/// Describes a single Academy-scoped permission entry contributed by a module permission catalog
/// so Academy IAM can seed the protected <c>academy_admin</c> role without referencing LMS module assemblies.
/// </summary>
public sealed record AcademyPermissionDescriptor(
    string Code,
    string Name,
    string Module);
