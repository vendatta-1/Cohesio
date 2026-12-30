using System;
using System.Linq;
using Cohesio.Billing.Domain;
using Cohesio.Billing.Presentation;
using Xunit;

namespace Cohesio.Billing.Architecture.Tests;

/// <summary>Clean Architecture dependency boundary tests for the Billing module.</summary>
public sealed class BillingArchitectureTests
{
    [Fact]
    public void Billing_layers_respect_clean_architecture_dependencies()
    {
        var domainRefs = typeof(Subscription).Assembly.GetReferencedAssemblies().Select(a => a.Name!).ToHashSet(StringComparer.OrdinalIgnoreCase);
        Assert.DoesNotContain("Cohesio.Billing.Application", domainRefs);
        Assert.DoesNotContain("Cohesio.Billing.Infrastructure", domainRefs);
        Assert.DoesNotContain("Cohesio.Billing.Presentation", domainRefs);
        Assert.DoesNotContain("Microsoft.EntityFrameworkCore", domainRefs);

        var appRefs = typeof(Cohesio.Billing.Application.DependencyInjection).Assembly.GetReferencedAssemblies().Select(a => a.Name!).ToHashSet(StringComparer.OrdinalIgnoreCase);
        Assert.DoesNotContain("Cohesio.Billing.Infrastructure", appRefs);
        Assert.DoesNotContain("Cohesio.Billing.Presentation", appRefs);
        Assert.DoesNotContain("Microsoft.EntityFrameworkCore", appRefs);

        var presRefs = typeof(BillingEndpoints).Assembly.GetReferencedAssemblies().Select(a => a.Name!).ToHashSet(StringComparer.OrdinalIgnoreCase);
        Assert.DoesNotContain("Cohesio.Billing.Infrastructure", presRefs);
        Assert.DoesNotContain("Microsoft.EntityFrameworkCore", presRefs);
    }
}
