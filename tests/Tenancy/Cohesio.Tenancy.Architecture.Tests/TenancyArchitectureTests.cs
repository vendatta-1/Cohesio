using System;
using System.Linq;
using Cohesio.Tenancy.Domain;
using Cohesio.Tenancy.Presentation;
using Xunit;

namespace Cohesio.Tenancy.Architecture.Tests;

/// <summary>Clean Architecture dependency boundary tests for the Tenancy module.</summary>
public sealed class TenancyArchitectureTests
{
    [Fact]
    public void Tenancy_layers_respect_clean_architecture_dependencies()
    {
        var domainRefs = typeof(Tenant).Assembly.GetReferencedAssemblies().Select(a => a.Name!).ToHashSet(StringComparer.OrdinalIgnoreCase);
        Assert.DoesNotContain("Cohesio.Tenancy.Application", domainRefs);
        Assert.DoesNotContain("Cohesio.Tenancy.Infrastructure", domainRefs);
        Assert.DoesNotContain("Cohesio.Tenancy.Presentation", domainRefs);
        Assert.DoesNotContain("Microsoft.EntityFrameworkCore", domainRefs);

        var appRefs = typeof(Cohesio.Tenancy.Application.DependencyInjection).Assembly.GetReferencedAssemblies().Select(a => a.Name!).ToHashSet(StringComparer.OrdinalIgnoreCase);
        Assert.DoesNotContain("Cohesio.Tenancy.Infrastructure", appRefs);
        Assert.DoesNotContain("Cohesio.Tenancy.Presentation", appRefs);
        Assert.DoesNotContain("Microsoft.EntityFrameworkCore", appRefs);

        var presRefs = typeof(TenancyEndpoints).Assembly.GetReferencedAssemblies().Select(a => a.Name!).ToHashSet(StringComparer.OrdinalIgnoreCase);
        Assert.DoesNotContain("Cohesio.Tenancy.Infrastructure", presRefs);
        Assert.DoesNotContain("Microsoft.EntityFrameworkCore", presRefs);
    }
}
