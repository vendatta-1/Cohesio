using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Cohesio.IAM.Infrastructure.Tenant.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialTenantIam : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "tenant_iam");

            migrationBuilder.CreateTable(
                name: "accounts",
                schema: "tenant_iam",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    identity_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    display_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    contact_email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    activated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    suspended_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    deactivated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    security_version = table.Column<long>(type: "bigint", nullable: false),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by_actor_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_by_actor_type = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    created_by_identity_context = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    created_by_context_id = table.Column<Guid>(type: "uuid", nullable: true),
                    modified_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    modified_by_actor_id = table.Column<Guid>(type: "uuid", nullable: true),
                    modified_by_actor_type = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    modified_by_identity_context = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    modified_by_context_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_accounts", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "auth_sessions",
                schema: "tenant_iam",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    identity_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    active_tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    token_family_id = table.Column<Guid>(type: "uuid", nullable: false),
                    refresh_token_hash = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    assurance = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    issued_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    expires_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    revoked_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    replaced_by_session_id = table.Column<Guid>(type: "uuid", nullable: true),
                    user_agent = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    ip_address = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_auth_sessions", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "authorization_delegations",
                schema: "tenant_iam",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    granting_membership_id = table.Column<Guid>(type: "uuid", nullable: false),
                    delegate_membership_id = table.Column<Guid>(type: "uuid", nullable: false),
                    allowed_role_id = table.Column<Guid>(type: "uuid", nullable: false),
                    scope_type = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    scope_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    effective_from_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    effective_until_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    revoked_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    revocation_reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by_actor_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_by_actor_type = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    created_by_identity_context = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    created_by_context_id = table.Column<Guid>(type: "uuid", nullable: true),
                    modified_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    modified_by_actor_id = table.Column<Guid>(type: "uuid", nullable: true),
                    modified_by_actor_type = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    modified_by_identity_context = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    modified_by_context_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_authorization_delegations", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "identity_users",
                schema: "tenant_iam",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    display_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    user_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    normalized_user_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    normalized_email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    email_confirmed = table.Column<bool>(type: "boolean", nullable: false),
                    password_hash = table.Column<string>(type: "text", nullable: true),
                    security_stamp = table.Column<string>(type: "text", nullable: true),
                    concurrency_stamp = table.Column<string>(type: "text", nullable: true),
                    phone_number = table.Column<string>(type: "text", nullable: true),
                    phone_number_confirmed = table.Column<bool>(type: "boolean", nullable: false),
                    two_factor_enabled = table.Column<bool>(type: "boolean", nullable: false),
                    lockout_end = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    lockout_enabled = table.Column<bool>(type: "boolean", nullable: false),
                    access_failed_count = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_identity_users", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "memberships",
                schema: "tenant_iam",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    joined_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    suspended_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    revoked_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    revocation_reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    version = table.Column<long>(type: "bigint", nullable: false),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by_actor_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_by_actor_type = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    created_by_identity_context = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    created_by_context_id = table.Column<Guid>(type: "uuid", nullable: true),
                    modified_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    modified_by_actor_id = table.Column<Guid>(type: "uuid", nullable: true),
                    modified_by_actor_type = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    modified_by_identity_context = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    modified_by_context_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_memberships", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "mfa_challenges",
                schema: "tenant_iam",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    challenge_token_hash = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    tenant_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    identity_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    requested_tenant_id = table.Column<Guid>(type: "uuid", nullable: true),
                    issued_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    expires_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    consumed_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_mfa_challenges", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "password_reset_tokens",
                schema: "tenant_iam",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    token_hash = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    tenant_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    identity_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    issued_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    expires_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    consumed_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    revoked_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_password_reset_tokens", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "permissions",
                schema: "tenant_iam",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    category = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by_actor_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_by_actor_type = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    created_by_identity_context = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    created_by_context_id = table.Column<Guid>(type: "uuid", nullable: true),
                    modified_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    modified_by_actor_id = table.Column<Guid>(type: "uuid", nullable: true),
                    modified_by_actor_type = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    modified_by_identity_context = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    modified_by_context_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_permissions", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "role_assignments",
                schema: "tenant_iam",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    membership_id = table.Column<Guid>(type: "uuid", nullable: false),
                    role_id = table.Column<Guid>(type: "uuid", nullable: false),
                    scope_type = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    scope_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    assigned_by_membership_id = table.Column<Guid>(type: "uuid", nullable: true),
                    delegation_id = table.Column<Guid>(type: "uuid", nullable: true),
                    assigned_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    effective_from_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    effective_until_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    revoked_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    revocation_reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by_actor_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_by_actor_type = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    created_by_identity_context = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    created_by_context_id = table.Column<Guid>(type: "uuid", nullable: true),
                    modified_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    modified_by_actor_id = table.Column<Guid>(type: "uuid", nullable: true),
                    modified_by_actor_type = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    modified_by_identity_context = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    modified_by_context_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_role_assignments", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "roles",
                schema: "tenant_iam",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: true),
                    code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    origin = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    version = table.Column<long>(type: "bigint", nullable: false),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by_actor_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_by_actor_type = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    created_by_identity_context = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    created_by_context_id = table.Column<Guid>(type: "uuid", nullable: true),
                    modified_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    modified_by_actor_id = table.Column<Guid>(type: "uuid", nullable: true),
                    modified_by_actor_type = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    modified_by_identity_context = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    modified_by_context_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_roles", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "identity_user_claims",
                schema: "tenant_iam",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    claim_type = table.Column<string>(type: "text", nullable: true),
                    claim_value = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_identity_user_claims", x => x.id);
                    table.ForeignKey(
                        name: "fk_identity_user_claims_identity_users_user_id",
                        column: x => x.user_id,
                        principalSchema: "tenant_iam",
                        principalTable: "identity_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "identity_user_logins",
                schema: "tenant_iam",
                columns: table => new
                {
                    login_provider = table.Column<string>(type: "text", nullable: false),
                    provider_key = table.Column<string>(type: "text", nullable: false),
                    provider_display_name = table.Column<string>(type: "text", nullable: true),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_identity_user_logins", x => new { x.login_provider, x.provider_key });
                    table.ForeignKey(
                        name: "fk_identity_user_logins_identity_users_user_id",
                        column: x => x.user_id,
                        principalSchema: "tenant_iam",
                        principalTable: "identity_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "identity_user_tokens",
                schema: "tenant_iam",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    login_provider = table.Column<string>(type: "text", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    value = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_identity_user_tokens", x => new { x.user_id, x.login_provider, x.name });
                    table.ForeignKey(
                        name: "fk_identity_user_tokens_identity_users_user_id",
                        column: x => x.user_id,
                        principalSchema: "tenant_iam",
                        principalTable: "identity_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "role_permissions",
                schema: "tenant_iam",
                columns: table => new
                {
                    role_id = table.Column<Guid>(type: "uuid", nullable: false),
                    permission_id = table.Column<Guid>(type: "uuid", nullable: false),
                    assigned_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_role_permissions", x => new { x.role_id, x.permission_id });
                    table.ForeignKey(
                        name: "fk_role_permissions_roles_role_id",
                        column: x => x.role_id,
                        principalSchema: "tenant_iam",
                        principalTable: "roles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_accounts_identity_user_id",
                schema: "tenant_iam",
                table: "accounts",
                column: "identity_user_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_accounts_status",
                schema: "tenant_iam",
                table: "accounts",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "ix_auth_sessions_refresh_token_hash",
                schema: "tenant_iam",
                table: "auth_sessions",
                column: "refresh_token_hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_auth_sessions_tenant_account_id",
                schema: "tenant_iam",
                table: "auth_sessions",
                column: "tenant_account_id");

            migrationBuilder.CreateIndex(
                name: "ix_auth_sessions_token_family_id",
                schema: "tenant_iam",
                table: "auth_sessions",
                column: "token_family_id");

            migrationBuilder.CreateIndex(
                name: "ix_authorization_delegations_tenant_id_delegate_membership_id_",
                schema: "tenant_iam",
                table: "authorization_delegations",
                columns: new[] { "tenant_id", "delegate_membership_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_identity_user_claims_user_id",
                schema: "tenant_iam",
                table: "identity_user_claims",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_identity_user_logins_user_id",
                schema: "tenant_iam",
                table: "identity_user_logins",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "EmailIndex",
                schema: "tenant_iam",
                table: "identity_users",
                column: "normalized_email");

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                schema: "tenant_iam",
                table: "identity_users",
                column: "normalized_user_name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_memberships_tenant_account_id_tenant_id",
                schema: "tenant_iam",
                table: "memberships",
                columns: new[] { "tenant_account_id", "tenant_id" });

            migrationBuilder.CreateIndex(
                name: "ix_memberships_tenant_id_status",
                schema: "tenant_iam",
                table: "memberships",
                columns: new[] { "tenant_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_mfa_challenges_challenge_token_hash",
                schema: "tenant_iam",
                table: "mfa_challenges",
                column: "challenge_token_hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_mfa_challenges_tenant_account_id",
                schema: "tenant_iam",
                table: "mfa_challenges",
                column: "tenant_account_id");

            migrationBuilder.CreateIndex(
                name: "ix_password_reset_tokens_tenant_account_id",
                schema: "tenant_iam",
                table: "password_reset_tokens",
                column: "tenant_account_id");

            migrationBuilder.CreateIndex(
                name: "ix_password_reset_tokens_token_hash",
                schema: "tenant_iam",
                table: "password_reset_tokens",
                column: "token_hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_permissions_code",
                schema: "tenant_iam",
                table: "permissions",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_role_assignments_role_id",
                schema: "tenant_iam",
                table: "role_assignments",
                column: "role_id");

            migrationBuilder.CreateIndex(
                name: "ix_role_assignments_tenant_id_membership_id_status",
                schema: "tenant_iam",
                table: "role_assignments",
                columns: new[] { "tenant_id", "membership_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_roles_tenant_id_code",
                schema: "tenant_iam",
                table: "roles",
                columns: new[] { "tenant_id", "code" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "accounts",
                schema: "tenant_iam");

            migrationBuilder.DropTable(
                name: "auth_sessions",
                schema: "tenant_iam");

            migrationBuilder.DropTable(
                name: "authorization_delegations",
                schema: "tenant_iam");

            migrationBuilder.DropTable(
                name: "identity_user_claims",
                schema: "tenant_iam");

            migrationBuilder.DropTable(
                name: "identity_user_logins",
                schema: "tenant_iam");

            migrationBuilder.DropTable(
                name: "identity_user_tokens",
                schema: "tenant_iam");

            migrationBuilder.DropTable(
                name: "memberships",
                schema: "tenant_iam");

            migrationBuilder.DropTable(
                name: "mfa_challenges",
                schema: "tenant_iam");

            migrationBuilder.DropTable(
                name: "password_reset_tokens",
                schema: "tenant_iam");

            migrationBuilder.DropTable(
                name: "permissions",
                schema: "tenant_iam");

            migrationBuilder.DropTable(
                name: "role_assignments",
                schema: "tenant_iam");

            migrationBuilder.DropTable(
                name: "role_permissions",
                schema: "tenant_iam");

            migrationBuilder.DropTable(
                name: "identity_users",
                schema: "tenant_iam");

            migrationBuilder.DropTable(
                name: "roles",
                schema: "tenant_iam");
        }
    }
}
