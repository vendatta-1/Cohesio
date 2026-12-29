using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.IAM.Domain.Platform.Permissions;
using Cohesio.IAM.Domain.Platform.Roles;

namespace Cohesio.IAM.Domain.Tests.Platform;

public sealed class PlatformRolesAndPermissionsTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 8, 0, 0, TimeSpan.Zero);
    private static readonly ActorReference SystemActor = new(Guid.NewGuid(), ActorType.System, IdentityContext.Platform);

    [Theory]
    [InlineData("platform.operators.view")]
    [InlineData("platform.customer-data-access.approve")]
    [InlineData("platform.roles.permissions.manage")]
    public void PlatformPermissionCode_accepts_valid_catalog_codes(string code)
    {
        var parsed = new PlatformPermissionCode(code);
        Assert.Equal(code, parsed.Value);
    }

    [Theory]
    [InlineData("tenant.view")]
    [InlineData("platform")]
    [InlineData("platform.single")]
    [InlineData("platform.bad code.view")]
    public void PlatformPermissionCode_rejects_invalid_codes(string code)
    {
        Assert.Throws<DomainRuleViolationException>(() => new PlatformPermissionCode(code));
    }

    [Fact]
    public void PlatformRole_manages_permissions_versions_and_lifecycle()
    {
        var permission = PlatformPermission.Create(
            PlatformPermissionId.New(),
            new PlatformPermissionCode(PlatformPermissionCatalog.OperatorsView),
            "View Operators",
            "View platform operator records",
            "operators",
            PlatformPermissionRiskLevel.Low,
            Now,
            SystemActor);

        var role = PlatformRole.Create(
            PlatformRoleId.New(),
            new PlatformRoleCode("platform_admin"),
            "Platform Administrator",
            "Administers platform operations",
            isSystemDefined: true,
            Now,
            SystemActor);

        Assert.True(role.IsActive);
        Assert.Equal(1, role.Version);

        role.AddPermission(permission, Now.AddMinutes(1), SystemActor);
        Assert.True(role.HasPermission(permission.Id));
        Assert.Equal(2, role.Version);

        // Duplicate permission rejected
        Assert.Throws<DomainRuleViolationException>(() => role.AddPermission(permission, Now.AddMinutes(2), SystemActor));

        role.RemovePermission(permission.Id, Now.AddMinutes(3), SystemActor);
        Assert.False(role.HasPermission(permission.Id));
        Assert.Equal(3, role.Version);

        // Deprecated permission cannot be added
        permission.Deprecate(Now.AddMinutes(4), SystemActor);
        Assert.Throws<DomainRuleViolationException>(() => role.AddPermission(permission, Now.AddMinutes(5), SystemActor));

        role.Deactivate(Now.AddMinutes(6), SystemActor);
        Assert.False(role.IsActive);
        Assert.Throws<DomainRuleViolationException>(() => role.Deactivate(Now.AddMinutes(7), SystemActor));

        role.Reactivate(Now.AddMinutes(8), SystemActor);
        Assert.True(role.IsActive);
    }
}
