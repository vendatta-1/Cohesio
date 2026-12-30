using System;
using System.Linq;
using Cohesio.People.Domain;
using Cohesio.People.Presentation;
using Xunit;

namespace Cohesio.People.Architecture.Tests;

/// <summary>Clean Architecture dependency boundary tests for the People module.</summary>
public sealed class PeopleArchitectureTests
{
    [Fact]
    public void People_layers_respect_clean_architecture_dependencies()
    {
        var domainRefs = typeof(Person).Assembly.GetReferencedAssemblies().Select(a => a.Name!).ToHashSet(StringComparer.OrdinalIgnoreCase);
        Assert.DoesNotContain("Cohesio.People.Application", domainRefs);
        Assert.DoesNotContain("Cohesio.People.Infrastructure", domainRefs);
        Assert.DoesNotContain("Cohesio.People.Presentation", domainRefs);
        Assert.DoesNotContain("Microsoft.EntityFrameworkCore", domainRefs);

        var appRefs = typeof(Cohesio.People.Application.DependencyInjection).Assembly.GetReferencedAssemblies().Select(a => a.Name!).ToHashSet(StringComparer.OrdinalIgnoreCase);
        Assert.DoesNotContain("Cohesio.People.Infrastructure", appRefs);
        Assert.DoesNotContain("Cohesio.People.Presentation", appRefs);
        Assert.DoesNotContain("Microsoft.EntityFrameworkCore", appRefs);

        var presRefs = typeof(PeopleEndpoints).Assembly.GetReferencedAssemblies().Select(a => a.Name!).ToHashSet(StringComparer.OrdinalIgnoreCase);
        Assert.DoesNotContain("Cohesio.People.Infrastructure", presRefs);
        Assert.DoesNotContain("Microsoft.EntityFrameworkCore", presRefs);
    }
}
