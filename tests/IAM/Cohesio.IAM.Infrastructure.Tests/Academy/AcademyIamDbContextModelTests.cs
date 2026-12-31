using System.Linq;
using Cohesio.BuildingBlocks.Infrastructure;
using Cohesio.IAM.Application.Academy.Abstractions;
using Cohesio.IAM.Domain.Academy.Accounts;
using Cohesio.IAM.Domain.Academy.Memberships;
using Cohesio.IAM.Domain.Academy.Permissions;
using Cohesio.IAM.Domain.Academy.Roles;
using Cohesio.IAM.Infrastructure;
using Cohesio.IAM.Infrastructure.Academy.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Cohesio.IAM.Infrastructure.Tests.Academy;

/// <summary>
/// Verifies <see cref="AcademyIamDbContext"/> EF Core model metadata, unique indexes, and per-Academy DI wiring.
/// </summary>
public sealed class AcademyIamDbContextModelTests
{
    private sealed class StaticAcademyConnectionStringProvider : IAcademyConnectionStringProvider
    {
        public string GetRequiredConnectionString() =>
            "Host=localhost;Database=cohesio_academy_test;Username=postgres;Password=postgres";
    }

    [Fact]
    public void AcademyIamDbContext_builds_model_with_academy_iam_schema_and_unique_indexes()
    {
        var options = new DbContextOptionsBuilder<AcademyIamDbContext>()
            .UseNpgsql("Host=localhost;Database=cohesio_academy_model_test;Username=postgres;Password=postgres")
            .UseSnakeCaseNamingConvention()
            .Options;

        using var dbContext = new AcademyIamDbContext(options);
        var model = dbContext.Model;

        Assert.Equal(AcademyIamDbContext.Schema, model.GetDefaultSchema());

        var accountEntity = model.FindEntityType(typeof(AcademyAccount));
        Assert.NotNull(accountEntity);
        Assert.Contains(accountEntity!.GetIndexes(), idx =>
            idx.IsUnique && idx.Properties.Any(p => p.Name == nameof(AcademyAccount.IdentityUserId)));
        Assert.Contains(accountEntity.GetIndexes(), idx =>
            idx.IsUnique &&
            idx.Properties.Any(p => p.Name == nameof(AcademyAccount.AcademyId)) &&
            idx.Properties.Any(p => p.Name == nameof(AcademyAccount.NormalizedLoginIdentifier)));

        var membershipEntity = model.FindEntityType(typeof(AcademyMembership));
        Assert.NotNull(membershipEntity);
        Assert.Contains(membershipEntity!.GetIndexes(), idx =>
            idx.IsUnique && idx.Properties.Any(p => p.Name == nameof(AcademyMembership.AcademyAccountId)));

        var roleEntity = model.FindEntityType(typeof(AcademyRole));
        Assert.NotNull(roleEntity);
        Assert.Contains(roleEntity!.GetIndexes(), idx =>
            idx.IsUnique &&
            idx.Properties.Any(p => p.Name == nameof(AcademyRole.AcademyId)) &&
            idx.Properties.Any(p => p.Name == nameof(AcademyRole.Code)));

        var permissionEntity = model.FindEntityType(typeof(AcademyPermission));
        Assert.NotNull(permissionEntity);
        Assert.Contains(permissionEntity!.GetIndexes(), idx =>
            idx.IsUnique && idx.Properties.Any(p => p.Name == nameof(AcademyPermission.Code)));
    }

    [Fact]
    public void AddAcademyIamInfrastructure_registers_all_academy_repositories_and_unit_of_work()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.ConfigureBuildingBlockInfrastructure();
        services.AddScoped<IAcademyConnectionStringProvider, StaticAcademyConnectionStringProvider>();
        services.AddAcademyIamInfrastructure();

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        Assert.NotNull(scope.ServiceProvider.GetRequiredService<AcademyIamDbContext>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IAcademyIamUnitOfWork>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IAcademyAccountRepository>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IAcademyMembershipRepository>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IAcademyPermissionRepository>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IAcademyRoleRepository>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IAcademyRoleAssignmentRepository>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IAcademyAuthorizationDelegationRepository>());
    }
}
