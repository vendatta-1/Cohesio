using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.Catalog.Domain;
using Cohesio.IAM.Application.Academy.Abstractions;
using Cohesio.IAM.Application.Academy.Authentication;
using Cohesio.IAM.Application.Platform.Abstractions;
using Cohesio.IAM.Application.Platform.Authentication;
using Cohesio.IAM.Application.Tenant.Abstractions;
using Cohesio.IAM.Application.Tenant.Authentication;
using Cohesio.IAM.Domain.Academy.Accounts;
using Cohesio.IAM.Domain.Academy.Memberships;
using Cohesio.IAM.Domain.Academy.Permissions;
using Cohesio.IAM.Domain.Academy.RoleAssignments;
using Cohesio.IAM.Domain.Academy.Roles;
using Cohesio.IAM.Domain.Academy.Scopes;
using Cohesio.Learning.Domain;
using Cohesio.Offerings.Domain;
using Cohesio.People.Domain;
using Cohesio.IAM.Domain.Platform.Operators;
using Cohesio.IAM.Domain.Platform.Permissions;
using Cohesio.IAM.Domain.Platform.RoleAssignments;
using Cohesio.IAM.Domain.Platform.Roles;
using Cohesio.IAM.Domain.Platform.Scopes;
using Cohesio.IAM.Domain.Tenant.Accounts;
using Cohesio.IAM.Domain.Tenant.Memberships;
using Cohesio.IAM.Domain.Tenant.Permissions;
using Cohesio.IAM.Domain.Tenant.RoleAssignments;
using Cohesio.IAM.Domain.Tenant.Roles;
using Cohesio.IAM.Domain.Tenant.Scopes;
using Cohesio.IAM.Infrastructure.Academy.Authentication;
using Cohesio.IAM.Infrastructure.Academy.Persistence;
using Cohesio.IAM.Infrastructure.Platform.Authentication;
using Cohesio.IAM.Infrastructure.Platform.Persistence;
using Cohesio.IAM.Infrastructure.Tenant.Authentication;
using Cohesio.IAM.Infrastructure.Tenant.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Cohesio.Api.Development;

/// <summary>
/// Idempotent Day-0 bootstrap seeder for local <c>Development</c> environments.
/// Seeds all three IAM permission catalogs, system administrator roles, and starter Platform, Tenant,
/// and Academy admin accounts with active memberships and full catalog role assignments.
/// </summary>
public sealed class DevelopmentIamSeeder
{
    private static readonly Guid SystemBootstrapActorId = Guid.Parse("00000000-0000-0000-0000-000000000001");

    /// <summary>
    /// Executes idempotent IAM seeding when <see cref="DevelopmentSeedOptions.Enabled"/> is <c>true</c>.
    /// Errors (such as unapplied EF Core migrations) are logged as warnings so the host still starts cleanly.
    /// </summary>
    public static async Task SeedAsync(IServiceProvider rootServices, CancellationToken cancellationToken = default)
    {
        using var scope = rootServices.CreateScope();
        var services = scope.ServiceProvider;
        var logger = services.GetRequiredService<ILogger<DevelopmentIamSeeder>>();
        var options = services.GetRequiredService<IOptions<DevelopmentSeedOptions>>().Value;

        if (!options.Enabled)
            return;

        var clock = services.GetRequiredService<IClock>();
        var now = clock.UtcNow;

        try
        {
            await SeedPlatformAsync(services, options, now, logger, cancellationToken);
            await SeedTenantAsync(services, options, now, logger, cancellationToken);
            await SeedAcademyAsync(services, options, now, logger, cancellationToken);

            logger.LogInformation(
                "Development IAM bootstrap seed ready. PlatformAdmin={PlatformEmail}, TenantAdmin={TenantEmail} (TenantId={TenantId}), AcademyAdmin={AcademyEmail} (AcademyId={AcademyId})",
                options.PlatformAdminEmail,
                options.TenantAdminEmail,
                options.DefaultTenantId,
                options.AcademyAdminEmail,
                options.DefaultAcademyId);
        }
        catch (Exception ex)
        {
            logger.LogWarning(
                ex,
                "Development IAM bootstrap seeding skipped because one or more IAM databases are unavailable or migrations have not been applied yet.");
        }
    }

    private static async Task SeedPlatformAsync(
        IServiceProvider services,
        DevelopmentSeedOptions options,
        DateTimeOffset now,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        var dbContext = services.GetRequiredService<PlatformIamDbContext>();
        var userManager = services.GetRequiredService<UserManager<PlatformIdentityUser>>();
        var operatorRepository = services.GetRequiredService<IPlatformOperatorRepository>();
        var authService = services.GetRequiredService<IPlatformAuthenticationService>();
        var systemActor = new ActorReference(SystemBootstrapActorId, ActorType.System, IdentityContext.Platform);

        var existingPermissions = await dbContext.Permissions.ToListAsync(cancellationToken);
        var permissionByCode = existingPermissions.ToDictionary(p => p.Code.Value, StringComparer.OrdinalIgnoreCase);

        foreach (var (name, code) in GetCatalogConstants(typeof(PlatformPermissionCatalog)))
        {
            if (permissionByCode.ContainsKey(code))
                continue;

            var resource = ExtractResourceSegment(code, "platform");
            var permission = PlatformPermission.Create(
                PlatformPermissionId.New(),
                new PlatformPermissionCode(code),
                name,
                $"Platform capability '{code}'.",
                resource,
                PlatformPermissionRiskLevel.High,
                now,
                systemActor);

            dbContext.Permissions.Add(permission);
            permissionByCode[code] = permission;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        var roles = await dbContext.Roles
            .Include(r => r.Permissions)
            .ToListAsync(cancellationToken);

        var superAdminRole = roles.FirstOrDefault(r => r.Code.Value == "platform_super_admin");
        if (superAdminRole is null)
        {
            superAdminRole = PlatformRole.Create(
                PlatformRoleId.New(),
                new PlatformRoleCode("platform_super_admin"),
                "Platform Super Administrator",
                "System-defined Platform Super Administrator role with full catalog capabilities.",
                isSystemDefined: true,
                now,
                systemActor);

            dbContext.Roles.Add(superAdminRole);
        }

        foreach (var permission in permissionByCode.Values.Where(p => p.IsActive))
        {
            if (!superAdminRole.HasPermission(permission.Id))
                superAdminRole.AddPermission(permission, now, systemActor);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        Guid operatorId;
        var existingUser = await userManager.FindByEmailAsync(options.PlatformAdminEmail);
        if (existingUser is null)
        {
            var provisionResult = await authService.ProvisionOperatorAsync(
                options.PlatformAdminEmail,
                "Development Platform Admin",
                options.PlatformAdminPassword,
                activateImmediately: true,
                systemActor,
                requireEmailConfirmation: false,
                cancellationToken);

            if (provisionResult.IsFailure)
            {
                logger.LogWarning("Could not seed dev Platform admin: {Error}", provisionResult.Error.Message);
                return;
            }

            operatorId = provisionResult.Value;
        }
        else
        {
            var existingOperator = await operatorRepository.GetByIdentityUserIdAsync(
                new PlatformIdentityUserId(existingUser.Id),
                cancellationToken);

            if (existingOperator is null)
                return;

            operatorId = existingOperator.Id.Value;
        }

        var operatorDomainId = new PlatformOperatorId(operatorId);
        var existingAssignments = await dbContext.RoleAssignments
            .Where(a => a.OperatorId == operatorDomainId)
            .ToListAsync(cancellationToken);

        if (!existingAssignments.Any(a => a.RoleId == superAdminRole.Id && a.Status == PlatformRoleAssignmentStatus.Active))
        {
            var assignment = PlatformRoleAssignment.Create(
                PlatformRoleAssignmentId.New(),
                operatorDomainId,
                superAdminRole.Id,
                PlatformScope.Platform(),
                now,
                now,
                effectiveUntilUtc: null,
                systemActor,
                activateImmediately: true);

            dbContext.RoleAssignments.Add(assignment);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    private static async Task SeedTenantAsync(
        IServiceProvider services,
        DevelopmentSeedOptions options,
        DateTimeOffset now,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        var dbContext = services.GetRequiredService<TenantIamDbContext>();
        var userManager = services.GetRequiredService<UserManager<TenantIdentityUser>>();
        var accountRepository = services.GetRequiredService<ITenantAccountRepository>();
        var authService = services.GetRequiredService<ITenantAuthenticationService>();
        var platformSystemActor = new ActorReference(SystemBootstrapActorId, ActorType.System, IdentityContext.Platform);

        var existingPermissions = await dbContext.Permissions.ToListAsync(cancellationToken);
        var permissionByCode = existingPermissions.ToDictionary(p => p.Code.Value, StringComparer.OrdinalIgnoreCase);

        foreach (var (name, code) in GetCatalogConstants(typeof(TenantPermissionCatalog)))
        {
            if (permissionByCode.ContainsKey(code))
                continue;

            var category = ExtractResourceSegment(code, "tenant");
            var permission = TenantPermission.Create(
                TenantPermissionId.New(),
                new TenantPermissionCode(code),
                name,
                $"Tenant capability '{code}'.",
                category,
                now,
                platformSystemActor);

            dbContext.Permissions.Add(permission);
            permissionByCode[code] = permission;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        var roles = await dbContext.Roles
            .Include(r => r.Permissions)
            .ToListAsync(cancellationToken);

        var tenantAdminRole = roles.FirstOrDefault(r =>
            r.Code.Value == "tenant_admin" && r.Origin == TenantRoleOrigin.SystemDefined);

        if (tenantAdminRole is null)
        {
            tenantAdminRole = TenantRole.CreateSystemDefined(
                TenantRoleId.New(),
                new TenantRoleCode("tenant_admin"),
                "Tenant Administrator",
                "System-defined Tenant Administrator role with full Tenant IAM catalog capabilities.",
                now,
                platformSystemActor);

            dbContext.Roles.Add(tenantAdminRole);
        }

        foreach (var permission in permissionByCode.Values.Where(p => p.IsActive))
        {
            if (!tenantAdminRole.HasPermission(permission.Id))
                tenantAdminRole.AddPermission(permission, now, platformSystemActor);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        Guid accountId;
        var existingUser = await userManager.FindByEmailAsync(options.TenantAdminEmail);
        if (existingUser is null)
        {
            var provisionResult = await authService.ProvisionAccountAsync(
                options.TenantAdminEmail,
                "Development Tenant Admin",
                options.TenantAdminPassword,
                initialTenantId: options.DefaultTenantId,
                activateImmediately: true,
                platformSystemActor,
                requireEmailConfirmation: false,
                cancellationToken);

            if (provisionResult.IsFailure)
            {
                logger.LogWarning("Could not seed dev Tenant admin: {Error}", provisionResult.Error.Message);
                return;
            }

            accountId = provisionResult.Value;
        }
        else
        {
            var existingAccount = await accountRepository.GetByIdentityUserIdAsync(
                new TenantIdentityUserId(existingUser.Id),
                cancellationToken);

            if (existingAccount is null)
                return;

            accountId = existingAccount.Id.Value;
        }

        var accountDomainId = new TenantAccountId(accountId);
        var membership = await dbContext.Memberships
            .FirstOrDefaultAsync(
                m => m.TenantAccountId == accountDomainId && m.TenantId == options.DefaultTenantId,
                cancellationToken);

        if (membership is null)
        {
            membership = TenantMembership.Create(
                TenantMembershipId.New(),
                accountDomainId,
                options.DefaultTenantId,
                now,
                platformSystemActor,
                activateImmediately: true);

            dbContext.Memberships.Add(membership);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        var existingAssignments = await dbContext.RoleAssignments
            .Where(a => a.MembershipId == membership.Id)
            .ToListAsync(cancellationToken);

        if (!existingAssignments.Any(a => a.RoleId == tenantAdminRole.Id && a.Status == TenantRoleAssignmentStatus.Active))
        {
            var assignment = TenantRoleAssignment.Create(
                TenantRoleAssignmentId.New(),
                options.DefaultTenantId,
                membership.Id,
                tenantAdminRole.Id,
                TenantScope.ForTenant(options.DefaultTenantId),
                now,
                now,
                effectiveUntilUtc: null,
                platformSystemActor,
                activateImmediately: true);

            dbContext.RoleAssignments.Add(assignment);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    private static async Task SeedAcademyAsync(
        IServiceProvider services,
        DevelopmentSeedOptions options,
        DateTimeOffset now,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        var dbContext = services.GetRequiredService<AcademyIamDbContext>();
        var userManager = services.GetRequiredService<UserManager<AcademyIdentityUser>>();
        var accountRepository = services.GetRequiredService<IAcademyAccountRepository>();
        var authService = services.GetRequiredService<IAcademyAuthenticationService>();
        var academySystemActor = new ActorReference(
            SystemBootstrapActorId,
            ActorType.System,
            IdentityContext.Academy,
            options.DefaultAcademyId);

        var existingPermissions = await dbContext.Permissions.ToListAsync(cancellationToken);
        var permissionByCode = existingPermissions.ToDictionary(p => p.Code.Value, StringComparer.OrdinalIgnoreCase);

        var academyCatalogs = new (Type CatalogType, string ModuleName)[]
        {
            (typeof(AcademyPermissionCatalog), "iam"),
            (typeof(PeoplePermissionCatalog), "people"),
            (typeof(CatalogPermissionCatalog), "catalog"),
            (typeof(OfferingsPermissionCatalog), "offerings"),
            (typeof(LearningPermissionCatalog), "learning")
        };

        foreach (var (catalogType, moduleName) in academyCatalogs)
        {
            foreach (var (name, code) in GetCatalogConstants(catalogType))
            {
                if (permissionByCode.ContainsKey(code))
                    continue;

                var permission = AcademyPermission.Create(
                    AcademyPermissionId.New(),
                    new AcademyPermissionCode(code),
                    name,
                    $"Academy capability '{code}'.",
                    module: moduleName,
                    now,
                    academySystemActor);

                dbContext.Permissions.Add(permission);
                permissionByCode[code] = permission;
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        var roles = await dbContext.Roles
            .Include(r => r.Permissions)
            .Where(r => r.AcademyId == options.DefaultAcademyId)
            .ToListAsync(cancellationToken);

        var academyAdminRole = roles.FirstOrDefault(r => r.Code.Value == "academy_admin");
        if (academyAdminRole is null)
        {
            academyAdminRole = AcademyRole.Create(
                AcademyRoleId.New(),
                options.DefaultAcademyId,
                new AcademyRoleCode("academy_admin"),
                "Academy Administrator",
                "Protected system-defined Academy Administrator role with full Academy IAM capabilities.",
                isSystemRole: true,
                isProtected: true,
                now,
                academySystemActor);

            dbContext.Roles.Add(academyAdminRole);
        }

        foreach (var permission in permissionByCode.Values.Where(p => p.IsActive))
        {
            if (!academyAdminRole.HasPermission(permission.Id))
                academyAdminRole.AddPermission(permission, now, academySystemActor);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        Guid accountId;
        var existingUser = await userManager.FindByEmailAsync(options.AcademyAdminEmail);
        if (existingUser is null)
        {
            var provisionResult = await authService.ProvisionAccountAsync(
                options.DefaultAcademyId,
                options.AcademyAdminEmail,
                "Development Academy Admin",
                options.AcademyAdminPassword,
                activateImmediately: true,
                academySystemActor,
                requireEmailConfirmation: false,
                cancellationToken);

            if (provisionResult.IsFailure)
            {
                logger.LogWarning("Could not seed dev Academy admin: {Error}", provisionResult.Error.Message);
                return;
            }

            accountId = provisionResult.Value;
        }
        else
        {
            var existingAccount = await accountRepository.GetByIdentityUserIdAsync(
                new AcademyIdentityUserId(existingUser.Id),
                cancellationToken);

            if (existingAccount is null)
                return;

            accountId = existingAccount.Id.Value;
        }

        var accountDomainId = new AcademyAccountId(accountId);
        var membership = await dbContext.Memberships
            .FirstOrDefaultAsync(
                m => m.AcademyAccountId == accountDomainId && m.AcademyId == options.DefaultAcademyId,
                cancellationToken);

        if (membership is null)
        {
            membership = AcademyMembership.Create(
                AcademyMembershipId.New(),
                options.DefaultAcademyId,
                accountDomainId,
                now,
                academySystemActor,
                activateImmediately: true);

            dbContext.Memberships.Add(membership);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        var existingAssignments = await dbContext.RoleAssignments
            .Where(a => a.MembershipId == membership.Id)
            .ToListAsync(cancellationToken);

        if (!existingAssignments.Any(a => a.RoleId == academyAdminRole.Id && a.Status == AcademyRoleAssignmentStatus.Active))
        {
            var assignment = AcademyRoleAssignment.Create(
                AcademyRoleAssignmentId.New(),
                options.DefaultAcademyId,
                membership.Id,
                academyAdminRole.Id,
                AcademyScope.ForAcademy(options.DefaultAcademyId),
                now,
                now,
                effectiveUntilUtc: null,
                academySystemActor,
                activateImmediately: true);

            dbContext.RoleAssignments.Add(assignment);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    private static IReadOnlyList<(string Name, string Code)> GetCatalogConstants(Type catalogType) =>
        catalogType
            .GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)
            .Where(f => f.IsLiteral && !f.IsInitOnly && f.FieldType == typeof(string))
            .Select(f => (f.Name, (string)f.GetRawConstantValue()!))
            .ToList();

    private static string ExtractResourceSegment(string code, string prefix)
    {
        var segments = code.Split('.', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length >= 2 && segments[0].Equals(prefix, StringComparison.OrdinalIgnoreCase))
            return segments[1];

        return segments.Length > 0 ? segments[0] : prefix;
    }
}
