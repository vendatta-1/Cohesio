using System;
using System.Linq;
using Cohesio.Catalog.Domain;
using Cohesio.Catalog.Presentation;
using Xunit;

namespace Cohesio.Catalog.Architecture.Tests;

/// <summary>Clean Architecture dependency boundary tests for the Catalog &amp; Curriculum module.</summary>
public sealed class CatalogArchitectureTests
{
    [Fact]
    public void Catalog_layers_respect_clean_architecture_dependencies()
    {
        var domainRefs = typeof(Course).Assembly.GetReferencedAssemblies().Select(a => a.Name!).ToHashSet(StringComparer.OrdinalIgnoreCase);
        Assert.DoesNotContain("Cohesio.Catalog.Application", domainRefs);
        Assert.DoesNotContain("Cohesio.Catalog.Infrastructure", domainRefs);
        Assert.DoesNotContain("Cohesio.Catalog.Presentation", domainRefs);
        Assert.DoesNotContain("Microsoft.EntityFrameworkCore", domainRefs);

        var appRefs = typeof(Cohesio.Catalog.Application.DependencyInjection).Assembly.GetReferencedAssemblies().Select(a => a.Name!).ToHashSet(StringComparer.OrdinalIgnoreCase);
        Assert.DoesNotContain("Cohesio.Catalog.Infrastructure", appRefs);
        Assert.DoesNotContain("Cohesio.Catalog.Presentation", appRefs);
        Assert.DoesNotContain("Microsoft.EntityFrameworkCore", appRefs);

        var presRefs = typeof(CatalogEndpoints).Assembly.GetReferencedAssemblies().Select(a => a.Name!).ToHashSet(StringComparer.OrdinalIgnoreCase);
        Assert.DoesNotContain("Cohesio.Catalog.Infrastructure", presRefs);
        Assert.DoesNotContain("Microsoft.EntityFrameworkCore", presRefs);
    }
}
