using System;
using System.Threading.Tasks;
using Cohesio.Billing.Domain;
using Cohesio.Billing.Infrastructure.Persistence;
using Cohesio.Billing.Infrastructure.Services;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Cohesio.Billing.Infrastructure.Tests;

/// <summary>Infrastructure tests verifying <see cref="BillingDbContext"/> schema and <see cref="TenantEntitlementChecker"/>.</summary>
public sealed class BillingInfrastructureTests
{
    [Fact]
    public async Task BillingDbContext_uses_billing_schema_and_enforces_entitlements()
    {
        var now = new DateTimeOffset(2026, 12, 30, 12, 0, 0, TimeSpan.Zero);
        var actor = new ActorReference(Guid.NewGuid(), ActorType.Human, IdentityContext.Platform);
        var tenantId = Guid.NewGuid();

        await using var db = new BillingDbContext(new DbContextOptionsBuilder<BillingDbContext>()
            .UseInMemoryDatabase($"billing-infra-{Guid.NewGuid():N}").Options);

        Assert.Equal("billing", db.Model.GetDefaultSchema());
        Assert.NotNull(db.Model.FindEntityType(typeof(Plan)));
        Assert.NotNull(db.Model.FindEntityType(typeof(PlanVersion)));
        Assert.NotNull(db.Model.FindEntityType(typeof(Subscription)));
        Assert.NotNull(db.Model.FindEntityType(typeof(BillingRecord)));
        Assert.NotNull(db.Model.FindEntityType(typeof(Payment)));

        var plan = Plan.Create(Guid.NewGuid(), "starter", "Starter", null, now, actor);
        var version = PlanVersion.Create(Guid.NewGuid(), plan.Id, 1, 19m, "USD", BillingInterval.Monthly, 1, 2, 100, now, actor);
        var sub = Subscription.Create(Guid.NewGuid(), tenantId, version.Id, BillingInterval.Monthly, now, actor);
        db.Plans.Add(plan);
        db.PlanVersions.Add(version);
        db.Subscriptions.Add(sub);
        await db.SaveChangesAsync();

        var checker = new TenantEntitlementChecker(db);
        Assert.True(await checker.CanCreateAcademyAsync(tenantId, 0));
        Assert.False(await checker.CanCreateAcademyAsync(tenantId, 1));
        Assert.True(await checker.CanCreateBranchAsync(tenantId, 1));
        Assert.False(await checker.CanCreateBranchAsync(tenantId, 2));
    }
}
