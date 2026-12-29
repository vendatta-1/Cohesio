using System.Reflection;
using Cohesio.IAM.Domain.Platform.Operators;

namespace Cohesio.IAM.Architecture.Tests;

public sealed class IamArchitectureTests
{
    private static readonly Assembly DomainAssembly = typeof(PlatformOperator).Assembly;
    private static readonly Assembly ApplicationAssembly = typeof(Cohesio.IAM.Application.DependencyInjection).Assembly;

    [Fact]
    public void Domain_must_not_reference_outer_layers_or_infrastructure_frameworks()
    {
        var referencedAssemblies = DomainAssembly.GetReferencedAssemblies()
            .Select(a => a.Name)
            .Where(name => name is not null)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        Assert.DoesNotContain("Cohesio.IAM.Application", referencedAssemblies);
        Assert.DoesNotContain("Cohesio.IAM.Infrastructure", referencedAssemblies);
        Assert.DoesNotContain("Cohesio.IAM.Presentation", referencedAssemblies);
        Assert.DoesNotContain("Microsoft.EntityFrameworkCore", referencedAssemblies);
        Assert.DoesNotContain("Microsoft.AspNetCore.Http", referencedAssemblies);
        Assert.DoesNotContain("MediatR", referencedAssemblies);
    }

    [Fact]
    public void Application_must_not_reference_infrastructure_or_presentation()
    {
        var referencedAssemblies = ApplicationAssembly.GetReferencedAssemblies()
            .Select(a => a.Name)
            .Where(name => name is not null)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        Assert.DoesNotContain("Cohesio.IAM.Infrastructure", referencedAssemblies);
        Assert.DoesNotContain("Cohesio.IAM.Presentation", referencedAssemblies);
        Assert.DoesNotContain("Microsoft.EntityFrameworkCore", referencedAssemblies);
    }

    [Theory]
    [InlineData("Cohesio.IAM.Domain.Platform", "Cohesio.IAM.Domain.Tenant", "Cohesio.IAM.Domain.Academy")]
    [InlineData("Cohesio.IAM.Domain.Tenant", "Cohesio.IAM.Domain.Platform", "Cohesio.IAM.Domain.Academy")]
    [InlineData("Cohesio.IAM.Domain.Academy", "Cohesio.IAM.Domain.Platform", "Cohesio.IAM.Domain.Tenant")]
    public void Identity_contexts_must_not_reference_each_others_domain_types(
        string sourceNamespace,
        string forbiddenNamespace1,
        string forbiddenNamespace2)
    {
        var contextTypes = DomainAssembly.GetTypes()
            .Where(t => t.Namespace is not null && t.Namespace.StartsWith(sourceNamespace, StringComparison.Ordinal))
            .ToList();

        Assert.NotEmpty(contextTypes);

        foreach (var type in contextTypes)
        {
            var memberTypes = type.GetProperties(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static)
                .Select(p => p.PropertyType)
                .Concat(type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static)
                    .Select(f => f.FieldType));

            foreach (var memberType in memberTypes)
            {
                var ns = memberType.Namespace ?? string.Empty;
                Assert.DoesNotContain(forbiddenNamespace1, ns);
                Assert.DoesNotContain(forbiddenNamespace2, ns);
            }
        }
    }

    [Fact]
    public void Presentation_assembly_must_not_reference_infrastructure()
    {
        var presentationAssembly = Assembly.Load("Cohesio.IAM.Presentation");
        var referencedAssemblies = presentationAssembly.GetReferencedAssemblies()
            .Select(a => a.Name)
            .Where(name => name is not null)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        Assert.DoesNotContain("Cohesio.IAM.Infrastructure", referencedAssemblies);
        Assert.DoesNotContain("Microsoft.EntityFrameworkCore", referencedAssemblies);
    }
}
