using System;
using System.Linq;
using Cohesio.Offerings.Domain;
using Cohesio.Offerings.Presentation;
using Xunit;

namespace Cohesio.Offerings.Architecture.Tests;

/// <summary>Clean Architecture dependency boundary tests for the Course Offerings module.</summary>
public sealed class OfferingsArchitectureTests
{
    [Fact]
    public void Offerings_layers_respect_clean_architecture_dependencies()
    {
        var domainRefs = typeof(CourseOffering).Assembly.GetReferencedAssemblies().Select(a => a.Name!).ToHashSet(StringComparer.OrdinalIgnoreCase);
        Assert.DoesNotContain("Cohesio.Offerings.Application", domainRefs);
        Assert.DoesNotContain("Cohesio.Offerings.Infrastructure", domainRefs);
        Assert.DoesNotContain("Cohesio.Offerings.Presentation", domainRefs);
        Assert.DoesNotContain("Microsoft.EntityFrameworkCore", domainRefs);

        var appRefs = typeof(Cohesio.Offerings.Application.DependencyInjection).Assembly.GetReferencedAssemblies().Select(a => a.Name!).ToHashSet(StringComparer.OrdinalIgnoreCase);
        Assert.DoesNotContain("Cohesio.Offerings.Infrastructure", appRefs);
        Assert.DoesNotContain("Cohesio.Offerings.Presentation", appRefs);
        Assert.DoesNotContain("Microsoft.EntityFrameworkCore", appRefs);

        var presRefs = typeof(OfferingsEndpoints).Assembly.GetReferencedAssemblies().Select(a => a.Name!).ToHashSet(StringComparer.OrdinalIgnoreCase);
        Assert.DoesNotContain("Cohesio.Offerings.Infrastructure", presRefs);
        Assert.DoesNotContain("Microsoft.EntityFrameworkCore", presRefs);
    }
}
