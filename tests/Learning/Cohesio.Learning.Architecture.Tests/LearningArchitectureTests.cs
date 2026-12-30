using System;
using System.Linq;
using Cohesio.Learning.Domain;
using Cohesio.Learning.Presentation;
using Xunit;

namespace Cohesio.Learning.Architecture.Tests;

/// <summary>Clean Architecture dependency boundary tests for the Learning &amp; Enrollment module.</summary>
public sealed class LearningArchitectureTests
{
    [Fact]
    public void Learning_layers_respect_clean_architecture_dependencies()
    {
        var domainRefs = typeof(Enrollment).Assembly.GetReferencedAssemblies().Select(a => a.Name!).ToHashSet(StringComparer.OrdinalIgnoreCase);
        Assert.DoesNotContain("Cohesio.Learning.Application", domainRefs);
        Assert.DoesNotContain("Cohesio.Learning.Infrastructure", domainRefs);
        Assert.DoesNotContain("Cohesio.Learning.Presentation", domainRefs);
        Assert.DoesNotContain("Microsoft.EntityFrameworkCore", domainRefs);

        var appRefs = typeof(Cohesio.Learning.Application.DependencyInjection).Assembly.GetReferencedAssemblies().Select(a => a.Name!).ToHashSet(StringComparer.OrdinalIgnoreCase);
        Assert.DoesNotContain("Cohesio.Learning.Infrastructure", appRefs);
        Assert.DoesNotContain("Cohesio.Learning.Presentation", appRefs);
        Assert.DoesNotContain("Microsoft.EntityFrameworkCore", appRefs);

        var presRefs = typeof(LearningEndpoints).Assembly.GetReferencedAssemblies().Select(a => a.Name!).ToHashSet(StringComparer.OrdinalIgnoreCase);
        Assert.DoesNotContain("Cohesio.Learning.Infrastructure", presRefs);
        Assert.DoesNotContain("Microsoft.EntityFrameworkCore", presRefs);
    }
}
