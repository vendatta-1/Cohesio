using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Cohesio.Catalog.Domain;
using Cohesio.IAM.Application.Academy.Authentication;
using Cohesio.IAM.Domain.Academy.Permissions;
using Cohesio.Learning.Domain;
using Cohesio.Offerings.Domain;
using Cohesio.People.Domain;

namespace Cohesio.Api.Providers;

/// <summary>
/// Aggregates Academy-scoped permission constants from IAM and every LMS domain module
/// so newly bootstrapped Academy administrator roles receive full Academy capabilities
/// without coupling <c>Cohesio.IAM</c> directly to module domain assemblies.
/// </summary>
public sealed class CompositeAcademyPermissionCatalogProvider : IAcademyPermissionCatalogProvider
{
    private static readonly (Type CatalogType, string ModuleName)[] Catalogs =
    [
        (typeof(AcademyPermissionCatalog), "iam"),
        (typeof(PeoplePermissionCatalog), "people"),
        (typeof(CatalogPermissionCatalog), "catalog"),
        (typeof(OfferingsPermissionCatalog), "offerings"),
        (typeof(LearningPermissionCatalog), "learning")
    ];

    private static readonly IReadOnlyList<AcademyPermissionDescriptor> CachedDescriptors = BuildDescriptors();

    /// <inheritdoc />
    public IReadOnlyList<AcademyPermissionDescriptor> GetAll() => CachedDescriptors;

    private static IReadOnlyList<AcademyPermissionDescriptor> BuildDescriptors()
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var list = new List<AcademyPermissionDescriptor>();

        foreach (var (catalogType, moduleName) in Catalogs)
        {
            var fields = catalogType.GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)
                .Where(f => f.IsLiteral && !f.IsInitOnly && f.FieldType == typeof(string));

            foreach (var field in fields)
            {
                var code = (string)field.GetRawConstantValue()!;
                if (seen.Add(code))
                    list.Add(new AcademyPermissionDescriptor(code, field.Name, moduleName));
            }
        }

        return list;
    }
}
