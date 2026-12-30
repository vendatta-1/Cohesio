using System;
using Cohesio.BuildingBlocks.Application.Abstractions.Idempotency;
using Cohesio.BuildingBlocks.Application.Abstractions.Inbox;
using Cohesio.BuildingBlocks.Application.Abstractions.Outbox;
using Cohesio.BuildingBlocks.Infrastructure.Persistence;
using Cohesio.IAM.Domain.Tenant.Accounts;
using Cohesio.IAM.Domain.Tenant.Delegations;
using Cohesio.IAM.Domain.Tenant.Memberships;
using Cohesio.IAM.Domain.Tenant.Permissions;
using Cohesio.IAM.Domain.Tenant.RoleAssignments;
using Cohesio.IAM.Domain.Tenant.Roles;
using Cohesio.IAM.Infrastructure.Tenant.Authentication;
using Cohesio.IAM.Infrastructure.Tenant.Persistence.Configurations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Cohesio.IAM.Infrastructure.Tenant.Persistence;

/// <summary>
/// Control Plane persistence context dedicated strictly to Tenant Administration IAM,
/// hosting Tenant domain aggregates and the isolated Tenant ASP.NET Core Identity user store
/// (without Identity role tables, because Cohesio Domain owns RBAC roles and scopes).
/// </summary>
public sealed class TenantIamDbContext(DbContextOptions<TenantIamDbContext> options)
    : IdentityUserContext<TenantIdentityUser, Guid>(options)
{
    public const string Schema = "tenant_iam";

    public DbSet<TenantAccount> Accounts => Set<TenantAccount>();
    public DbSet<TenantMembership> Memberships => Set<TenantMembership>();
    public DbSet<TenantPermission> Permissions => Set<TenantPermission>();
    public DbSet<TenantRole> Roles => Set<TenantRole>();
    public DbSet<TenantRoleAssignment> RoleAssignments => Set<TenantRoleAssignment>();
    public DbSet<TenantAuthorizationDelegation> Delegations => Set<TenantAuthorizationDelegation>();
    public DbSet<TenantAuthSession> AuthSessions => Set<TenantAuthSession>();
    public DbSet<TenantMfaChallenge> MfaChallenges => Set<TenantMfaChallenge>();
    public DbSet<TenantPasswordResetToken> PasswordResetTokens => Set<TenantPasswordResetToken>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<InboxMessage> InboxMessages => Set<InboxMessage>();
    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema(Schema);

        modelBuilder.Entity<TenantIdentityUser>(b =>
        {
            b.ToTable("identity_users", Schema);
            b.Property(u => u.DisplayName).HasMaxLength(200);
        });
        modelBuilder.Entity<IdentityUserClaim<Guid>>().ToTable("identity_user_claims", Schema);
        modelBuilder.Entity<IdentityUserLogin<Guid>>().ToTable("identity_user_logins", Schema);
        modelBuilder.Entity<IdentityUserToken<Guid>>().ToTable("identity_user_tokens", Schema);

        modelBuilder.ApplyConfiguration(new TenantAccountConfiguration());
        modelBuilder.ApplyConfiguration(new TenantMembershipConfiguration());
        modelBuilder.ApplyConfiguration(new TenantPermissionConfiguration());
        modelBuilder.ApplyConfiguration(new TenantRoleConfiguration());
        modelBuilder.ApplyConfiguration(new TenantRoleAssignmentConfiguration());
        modelBuilder.ApplyConfiguration(new TenantAuthorizationDelegationConfiguration());
        modelBuilder.ApplyConfiguration(new TenantAuthSessionConfiguration());
        modelBuilder.ApplyConfiguration(new TenantMfaChallengeConfiguration());
        modelBuilder.ApplyConfiguration(new TenantPasswordResetTokenConfiguration());
        modelBuilder.ConfigureOutboxAndInbox(Schema);
        modelBuilder.ConfigureIdempotencyRecords(Schema);
    }
}
