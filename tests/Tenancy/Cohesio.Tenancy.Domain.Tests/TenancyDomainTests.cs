using System;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.Tenancy.Domain;
using Xunit;

namespace Cohesio.Tenancy.Domain.Tests;

/// <summary>Unit tests for Tenancy domain aggregates and lifecycle invariants.</summary>
public sealed class TenancyDomainTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 30, 12, 0, 0, TimeSpan.Zero);
    private static readonly ActorReference PlatformActor = new(Guid.NewGuid(), ActorType.Human, IdentityContext.Platform);

    [Fact]
    public void Tenant_lifecycle_supports_suspend_reactivate_and_archive_and_rejects_invalid_transitions()
    {
        var tenant = Tenant.Create(Guid.NewGuid(), "Acme Edu", "Acme LLC", "Academy", Now, PlatformActor);
        Assert.Equal(TenantStatus.Active, tenant.Status);
        Assert.Equal("ACME EDU", tenant.NormalizedName);

        Assert.Throws<DomainRuleViolationException>(() => tenant.Reactivate(Now, PlatformActor));

        tenant.Suspend(Now.AddMinutes(1), PlatformActor);
        Assert.Equal(TenantStatus.Suspended, tenant.Status);
        Assert.Throws<DomainRuleViolationException>(() => tenant.Suspend(Now.AddMinutes(2), PlatformActor));

        tenant.Reactivate(Now.AddMinutes(3), PlatformActor);
        Assert.Equal(TenantStatus.Active, tenant.Status);

        tenant.Archive(Now.AddMinutes(4), PlatformActor);
        Assert.Equal(TenantStatus.Archived, tenant.Status);
        Assert.NotNull(tenant.ArchivedAtUtc);
        Assert.Throws<DomainRuleViolationException>(() => tenant.Archive(Now.AddMinutes(5), PlatformActor));
    }

    [Fact]
    public void AcademyDomain_auto_verifies_platform_subdomains_and_marks_custom_domains_pending()
    {
        var academyId = Guid.NewGuid();
        var sub = AcademyDomain.Create(Guid.NewGuid(), academyId, "Demo.Cohesio.Local", AcademyDomainType.PlatformManagedSubdomain, true, Now, PlatformActor);
        var custom = AcademyDomain.Create(Guid.NewGuid(), academyId, "learn.acme.com", AcademyDomainType.CustomDomain, false, Now, PlatformActor);

        Assert.Equal("demo.cohesio.local", sub.NormalizedHostname);
        Assert.Equal(DomainVerificationStatus.Verified, sub.VerificationStatus);
        Assert.NotNull(sub.VerifiedAtUtc);

        Assert.Equal(DomainVerificationStatus.Pending, custom.VerificationStatus);
        Assert.Null(custom.VerifiedAtUtc);
    }
}
