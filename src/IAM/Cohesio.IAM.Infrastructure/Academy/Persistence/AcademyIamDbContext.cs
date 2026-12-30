using System;
using Cohesio.BuildingBlocks.Application.Abstractions.Idempotency;
using Cohesio.BuildingBlocks.Application.Abstractions.Inbox;
using Cohesio.BuildingBlocks.Application.Abstractions.Outbox;
using Cohesio.BuildingBlocks.Infrastructure.Persistence;
using Cohesio.IAM.Domain.Academy.Accounts;
using Cohesio.IAM.Domain.Academy.Delegations;
using Cohesio.IAM.Domain.Academy.Memberships;
using Cohesio.IAM.Domain.Academy.Permissions;
using Cohesio.IAM.Domain.Academy.RoleAssignments;
using Cohesio.IAM.Domain.Academy.Roles;
using Cohesio.IAM.Infrastructure.Academy.Authentication;
using Cohesio.IAM.Infrastructure.Academy.Persistence.Configurations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Cohesio.IAM.Infrastructure.Academy.Persistence;

/// <summary>
/// Academy Data Plane persistence context dedicated exclusively to one Academy's isolated IAM database
/// (ADR-0021 / ADR-0023), hosting Academy domain aggregates and the Academy-local ASP.NET Core Identity store
/// (without Identity role tables, because Cohesio Domain owns Academy roles and Branch-scoped assignments).
/// </summary>
public sealed class AcademyIamDbContext(DbContextOptions<AcademyIamDbContext> options)
    : IdentityUserContext<AcademyIdentityUser, Guid>(options)
{
    /// <summary>Default PostgreSQL schema owned by Academy IAM inside each Academy database.</summary>
    public const string Schema = "academy_iam";

    public DbSet<AcademyAccount> Accounts => Set<AcademyAccount>();
    public DbSet<AcademyMembership> Memberships => Set<AcademyMembership>();
    public DbSet<AcademyPermission> Permissions => Set<AcademyPermission>();
    public DbSet<AcademyRole> Roles => Set<AcademyRole>();
    public DbSet<AcademyRoleAssignment> RoleAssignments => Set<AcademyRoleAssignment>();
    public DbSet<AcademyAuthorizationDelegation> Delegations => Set<AcademyAuthorizationDelegation>();
    public DbSet<AcademyAuthSession> AuthSessions => Set<AcademyAuthSession>();
    public DbSet<AcademyMfaChallenge> MfaChallenges => Set<AcademyMfaChallenge>();
    public DbSet<AcademyPasswordResetToken> PasswordResetTokens => Set<AcademyPasswordResetToken>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<InboxMessage> InboxMessages => Set<InboxMessage>();
    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();

    /// <summary>Configures Academy IAM entities, isolated Identity tables, unique indexes, value conversions, and audit columns.</summary>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema(Schema);

        modelBuilder.Entity<AcademyIdentityUser>(b =>
        {
            b.ToTable("identity_users", Schema);
            b.Property(u => u.DisplayName).HasMaxLength(200);
        });
        modelBuilder.Entity<IdentityUserClaim<Guid>>().ToTable("identity_user_claims", Schema);
        modelBuilder.Entity<IdentityUserLogin<Guid>>().ToTable("identity_user_logins", Schema);
        modelBuilder.Entity<IdentityUserToken<Guid>>().ToTable("identity_user_tokens", Schema);

        modelBuilder.ApplyConfiguration(new AcademyAccountConfiguration());
        modelBuilder.ApplyConfiguration(new AcademyMembershipConfiguration());
        modelBuilder.ApplyConfiguration(new AcademyPermissionConfiguration());
        modelBuilder.ApplyConfiguration(new AcademyRoleConfiguration());
        modelBuilder.ApplyConfiguration(new AcademyRoleAssignmentConfiguration());
        modelBuilder.ApplyConfiguration(new AcademyAuthorizationDelegationConfiguration());
        modelBuilder.ApplyConfiguration(new AcademyAuthSessionConfiguration());
        modelBuilder.ApplyConfiguration(new AcademyMfaChallengeConfiguration());
        modelBuilder.ApplyConfiguration(new AcademyPasswordResetTokenConfiguration());
        modelBuilder.ConfigureOutboxAndInbox(Schema);
        modelBuilder.ConfigureIdempotencyRecords(Schema);
    }
}
