using System;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.Tenancy.Domain;
using Cohesio.Tenancy.Infrastructure.Persistence;
using Cohesio.Tenancy.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Cohesio.Tenancy.Infrastructure.Tests;

/// <summary>Infrastructure tests verifying <see cref="TenancyDbContext"/> schema and <see cref="TenancyAcademyBranchValidator"/>.</summary>
public sealed class TenancyInfrastructureTests
{
    [Fact]
    public async Task TenancyDbContext_uses_tenancy_schema_and_validates_branch_ownership()
    {
        var now = new DateTimeOffset(2026, 12, 30, 12, 0, 0, TimeSpan.Zero);
        var actor = new ActorReference(Guid.NewGuid(), ActorType.Human, IdentityContext.Platform);

        await using var db = new TenancyDbContext(new DbContextOptionsBuilder<TenancyDbContext>()
            .UseInMemoryDatabase($"tenancy-infra-{Guid.NewGuid():N}").Options);

        Assert.Equal("tenancy", db.Model.GetDefaultSchema());
        Assert.NotNull(db.Model.FindEntityType(typeof(Tenant)));
        Assert.NotNull(db.Model.FindEntityType(typeof(Academy)));
        Assert.NotNull(db.Model.FindEntityType(typeof(Branch)));
        Assert.NotNull(db.Model.FindEntityType(typeof(AcademyDomain)));
        Assert.NotNull(db.Model.FindEntityType(typeof(AcademyDatabaseRegistration)));

        var tenantId = Guid.NewGuid();
        var academyId = Guid.NewGuid();
        var branchId = Guid.NewGuid();

        db.Tenants.Add(Tenant.Create(tenantId, "Org", null, null, now, actor));
        db.Academies.Add(Academy.Create(academyId, tenantId, "Acad", "Acad", now, actor));
        db.Branches.Add(Branch.Create(branchId, academyId, "Main", "MAIN", "Online", now, actor));
        await db.SaveChangesAsync();

        var validator = new TenancyAcademyBranchValidator(db);
        Assert.True(await validator.BranchBelongsToAcademyAsync(academyId, branchId));
        Assert.False(await validator.BranchBelongsToAcademyAsync(Guid.NewGuid(), branchId));
    }
}
