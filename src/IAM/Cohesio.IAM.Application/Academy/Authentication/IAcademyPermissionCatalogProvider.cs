using System.Collections.Generic;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>
/// Supplies the complete set of Academy-scoped permission definitions (IAM plus installed LMS modules)
/// when bootstrapping a new Academy's administrator role.
/// </summary>
public interface IAcademyPermissionCatalogProvider
{
    /// <summary>Returns all registered Academy-scoped permission descriptors.</summary>
    IReadOnlyList<AcademyPermissionDescriptor> GetAll();
}
