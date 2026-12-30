using System;
using Cohesio.BuildingBlocks.Application.Abstractions.Idempotency;
using Cohesio.BuildingBlocks.Application.Abstractions.Inbox;
using Cohesio.BuildingBlocks.Application.Abstractions.Outbox;
using Cohesio.BuildingBlocks.Infrastructure.Persistence;
using Cohesio.IAM.Domain.Platform.Delegations;
using Cohesio.IAM.Domain.Platform.Operators;
using Cohesio.IAM.Domain.Platform.Permissions;
using Cohesio.IAM.Domain.Platform.RoleAssignments;
using Cohesio.IAM.Domain.Platform.Roles;
using Cohesio.IAM.Infrastructure.Platform.Authentication;
using Cohesio.IAM.Infrastructure.Platform.Persistence.Configurations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Cohesio.IAM.Infrastructure.Platform.Persistence;

/// <summary>
/// Control Plane persistence context dedicated to the Platform IAM identity context,
/// hosting both Platform domain aggregates and the isolated Platform ASP.NET Core Identity user store
/// (without Identity role tables, because Cohesio Domain owns RBAC roles and scopes).
/// </summary>
public sealed class PlatformIamDbContext(DbContextOptions<PlatformIamDbContext> options)
    : IdentityUserContext<PlatformIdentityUser, Guid>(options)
{
    public const string Schema = "platform_iam";

    public DbSet<PlatformOperator> Operators => Set<PlatformOperator>();
    public DbSet<PlatformPermission> Permissions => Set<PlatformPermission>();
    public DbSet<PlatformRole> Roles => Set<PlatformRole>();
    public DbSet<PlatformRoleAssignment> RoleAssignments => Set<PlatformRoleAssignment>();
    public DbSet<PlatformAuthorizationDelegation> Delegations => Set<PlatformAuthorizationDelegation>();
    public DbSet<PlatformAuthSession> AuthSessions => Set<PlatformAuthSession>();
    public DbSet<PlatformMfaChallenge> MfaChallenges => Set<PlatformMfaChallenge>();
    public DbSet<PlatformPasswordResetToken> PasswordResetTokens => Set<PlatformPasswordResetToken>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<InboxMessage> InboxMessages => Set<InboxMessage>();
    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema(Schema);

        modelBuilder.Entity<PlatformIdentityUser>(b =>
        {
            b.ToTable("identity_users", Schema);
            b.Property(u => u.DisplayName).HasMaxLength(200);
        });
        modelBuilder.Entity<IdentityUserClaim<Guid>>().ToTable("identity_user_claims", Schema);
        modelBuilder.Entity<IdentityUserLogin<Guid>>().ToTable("identity_user_logins", Schema);
        modelBuilder.Entity<IdentityUserToken<Guid>>().ToTable("identity_user_tokens", Schema);

        modelBuilder.ApplyConfiguration(new PlatformOperatorConfiguration());
        modelBuilder.ApplyConfiguration(new PlatformPermissionConfiguration());
        modelBuilder.ApplyConfiguration(new PlatformRoleConfiguration());
        modelBuilder.ApplyConfiguration(new PlatformRoleAssignmentConfiguration());
        modelBuilder.ApplyConfiguration(new PlatformAuthorizationDelegationConfiguration());
        modelBuilder.ApplyConfiguration(new PlatformAuthSessionConfiguration());
        modelBuilder.ApplyConfiguration(new PlatformMfaChallengeConfiguration());
        modelBuilder.ApplyConfiguration(new PlatformPasswordResetTokenConfiguration());
        modelBuilder.ConfigureOutboxAndInbox(Schema);
        modelBuilder.ConfigureIdempotencyRecords(Schema);
    }
}
