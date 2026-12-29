using Cohesio.BuildingBlocks.Infrastructure;
using Cohesio.IAM.Application.Platform.Abstractions;
using Cohesio.IAM.Domain.Platform.Operators;
using Cohesio.IAM.Domain.Platform.Permissions;
using Cohesio.IAM.Domain.Platform.Roles;
using Cohesio.IAM.Infrastructure;
using Cohesio.IAM.Infrastructure.Platform.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Cohesio.IAM.Infrastructure.Tests.Platform;

public sealed class PlatformIamDbContextModelTests
{
    [Fact]
    public void PlatformIamDbContext_builds_model_with_expected_schema_and_unique_indexes()
    {
        var options = new DbContextOptionsBuilder<PlatformIamDbContext>()
            .UseNpgsql("Host=localhost;Database=cohesio_model_test;Username=postgres;Password=postgres")
            .UseSnakeCaseNamingConvention()
            .Options;

        using var dbContext = new PlatformIamDbContext(options);
        var model = dbContext.Model;

        Assert.Equal(PlatformIamDbContext.Schema, model.GetDefaultSchema());

        var operatorEntity = model.FindEntityType(typeof(PlatformOperator));
        Assert.NotNull(operatorEntity);
        Assert.Contains(operatorEntity!.GetIndexes(), idx =>
            idx.IsUnique && idx.Properties.Any(p => p.Name == nameof(PlatformOperator.IdentityUserId)));

        var roleEntity = model.FindEntityType(typeof(PlatformRole));
        Assert.NotNull(roleEntity);
        Assert.Contains(roleEntity!.GetIndexes(), idx =>
            idx.IsUnique && idx.Properties.Any(p => p.Name == nameof(PlatformRole.Code)));

        var permissionEntity = model.FindEntityType(typeof(PlatformPermission));
        Assert.NotNull(permissionEntity);
        Assert.Contains(permissionEntity!.GetIndexes(), idx =>
            idx.IsUnique && idx.Properties.Any(p => p.Name == nameof(PlatformPermission.Code)));
    }

    [Fact]
    public void AddPlatformIamInfrastructure_registers_all_platform_repositories_and_unit_of_work()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.ConfigureBuildingBlockInfrastructure();
        services.AddPlatformIamInfrastructure("Host=localhost;Database=cohesio_di_test;Username=postgres;Password=postgres");

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        Assert.NotNull(scope.ServiceProvider.GetRequiredService<PlatformIamDbContext>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IPlatformIamUnitOfWork>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IPlatformOperatorRepository>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IPlatformPermissionRepository>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IPlatformRoleRepository>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IPlatformRoleAssignmentRepository>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IPlatformAuthorizationDelegationRepository>());
    }
}
