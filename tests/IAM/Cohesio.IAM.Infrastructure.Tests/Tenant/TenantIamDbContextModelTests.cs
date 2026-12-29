using Cohesio.BuildingBlocks.Infrastructure;
using Cohesio.IAM.Application.Tenant.Abstractions;
using Cohesio.IAM.Domain.Tenant.Accounts;
using Cohesio.IAM.Domain.Tenant.Permissions;
using Cohesio.IAM.Domain.Tenant.Roles;
using Cohesio.IAM.Infrastructure;
using Cohesio.IAM.Infrastructure.Tenant.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Cohesio.IAM.Infrastructure.Tests.Tenant;

public sealed class TenantIamDbContextModelTests
{
    [Fact]
    public void TenantIamDbContext_builds_model_with_tenant_iam_schema_and_unique_indexes()
    {
        var options = new DbContextOptionsBuilder<TenantIamDbContext>()
            .UseNpgsql("Host=localhost;Database=cohesio_tenant_model_test;Username=postgres;Password=postgres")
            .UseSnakeCaseNamingConvention()
            .Options;

        using var dbContext = new TenantIamDbContext(options);
        var model = dbContext.Model;

        Assert.Equal(TenantIamDbContext.Schema, model.GetDefaultSchema());

        var accountEntity = model.FindEntityType(typeof(TenantAccount));
        Assert.NotNull(accountEntity);
        Assert.Contains(accountEntity!.GetIndexes(), idx =>
            idx.IsUnique && idx.Properties.Any(p => p.Name == nameof(TenantAccount.IdentityUserId)));

        var permissionEntity = model.FindEntityType(typeof(TenantPermission));
        Assert.NotNull(permissionEntity);
        Assert.Contains(permissionEntity!.GetIndexes(), idx =>
            idx.IsUnique && idx.Properties.Any(p => p.Name == nameof(TenantPermission.Code)));

        var roleEntity = model.FindEntityType(typeof(TenantRole));
        Assert.NotNull(roleEntity);
        Assert.Contains(roleEntity!.GetIndexes(), idx =>
            idx.IsUnique &&
            idx.Properties.Any(p => p.Name == nameof(TenantRole.TenantId)) &&
            idx.Properties.Any(p => p.Name == nameof(TenantRole.Code)));
    }

    [Fact]
    public void AddTenantIamInfrastructure_registers_all_tenant_repositories_and_unit_of_work()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.ConfigureBuildingBlockInfrastructure();
        services.AddTenantIamInfrastructure("Host=localhost;Database=cohesio_tenant_di_test;Username=postgres;Password=postgres");

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        Assert.NotNull(scope.ServiceProvider.GetRequiredService<TenantIamDbContext>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<ITenantIamUnitOfWork>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<ITenantAccountRepository>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<ITenantMembershipRepository>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<ITenantPermissionRepository>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<ITenantRoleRepository>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<ITenantRoleAssignmentRepository>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<ITenantAuthorizationDelegationRepository>());
    }
}
