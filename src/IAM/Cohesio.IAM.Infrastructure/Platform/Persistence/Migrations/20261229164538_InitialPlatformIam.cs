using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Cohesio.IAM.Infrastructure.Platform.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialPlatformIam : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "platform_iam");

            migrationBuilder.CreateTable(
                name: "auth_sessions",
                schema: "platform_iam",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    platform_operator_id = table.Column<Guid>(type: "uuid", nullable: false),
                    identity_user_id = table.Column<Guid>(type: "uuid", nullable: false),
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
                name: "identity_users",
                schema: "platform_iam",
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
                name: "mfa_challenges",
                schema: "platform_iam",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    challenge_token_hash = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    platform_operator_id = table.Column<Guid>(type: "uuid", nullable: false),
                    identity_user_id = table.Column<Guid>(type: "uuid", nullable: false),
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
                schema: "platform_iam",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    token_hash = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    platform_operator_id = table.Column<Guid>(type: "uuid", nullable: false),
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
                name: "platform_authorization_delegations",
                schema: "platform_iam",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    delegator_operator_id = table.Column<Guid>(type: "uuid", nullable: false),
                    delegate_operator_id = table.Column<Guid>(type: "uuid", nullable: false),
                    allowed_role_id = table.Column<Guid>(type: "uuid", nullable: false),
                    scope_type = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    scope_id = table.Column<Guid>(type: "uuid", nullable: true),
                    status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    effective_from_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    effective_until_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    revoked_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    revoked_by_operator_id = table.Column<Guid>(type: "uuid", nullable: true),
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
                    table.PrimaryKey("pk_platform_authorization_delegations", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "platform_operators",
                schema: "platform_iam",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    identity_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    display_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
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
                    table.PrimaryKey("pk_platform_operators", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "platform_permissions",
                schema: "platform_iam",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    resource = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    risk_level = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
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
                    table.PrimaryKey("pk_platform_permissions", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "platform_role_assignments",
                schema: "platform_iam",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    operator_id = table.Column<Guid>(type: "uuid", nullable: false),
                    role_id = table.Column<Guid>(type: "uuid", nullable: false),
                    scope_type = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    scope_id = table.Column<Guid>(type: "uuid", nullable: true),
                    status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    assigned_by_operator_id = table.Column<Guid>(type: "uuid", nullable: true),
                    delegation_id = table.Column<Guid>(type: "uuid", nullable: true),
                    assigned_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    effective_from_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    effective_until_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    revoked_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    revoked_by_operator_id = table.Column<Guid>(type: "uuid", nullable: true),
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
                    table.PrimaryKey("pk_platform_role_assignments", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "platform_roles",
                schema: "platform_iam",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    is_system_defined = table.Column<bool>(type: "boolean", nullable: false),
                    status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    version = table.Column<int>(type: "integer", nullable: false),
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
                    table.PrimaryKey("pk_platform_roles", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "identity_user_claims",
                schema: "platform_iam",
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
                        principalSchema: "platform_iam",
                        principalTable: "identity_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "identity_user_logins",
                schema: "platform_iam",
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
                        principalSchema: "platform_iam",
                        principalTable: "identity_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "identity_user_tokens",
                schema: "platform_iam",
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
                        principalSchema: "platform_iam",
                        principalTable: "identity_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "platform_role_permissions",
                schema: "platform_iam",
                columns: table => new
                {
                    role_id = table.Column<Guid>(type: "uuid", nullable: false),
                    permission_id = table.Column<Guid>(type: "uuid", nullable: false),
                    assigned_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    assigned_by_operator_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_platform_role_permissions", x => new { x.role_id, x.permission_id });
                    table.ForeignKey(
                        name: "fk_platform_role_permissions_platform_roles_role_id",
                        column: x => x.role_id,
                        principalSchema: "platform_iam",
                        principalTable: "platform_roles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_auth_sessions_platform_operator_id",
                schema: "platform_iam",
                table: "auth_sessions",
                column: "platform_operator_id");

            migrationBuilder.CreateIndex(
                name: "ix_auth_sessions_refresh_token_hash",
                schema: "platform_iam",
                table: "auth_sessions",
                column: "refresh_token_hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_auth_sessions_token_family_id",
                schema: "platform_iam",
                table: "auth_sessions",
                column: "token_family_id");

            migrationBuilder.CreateIndex(
                name: "ix_identity_user_claims_user_id",
                schema: "platform_iam",
                table: "identity_user_claims",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_identity_user_logins_user_id",
                schema: "platform_iam",
                table: "identity_user_logins",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "EmailIndex",
                schema: "platform_iam",
                table: "identity_users",
                column: "normalized_email");

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                schema: "platform_iam",
                table: "identity_users",
                column: "normalized_user_name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_mfa_challenges_challenge_token_hash",
                schema: "platform_iam",
                table: "mfa_challenges",
                column: "challenge_token_hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_mfa_challenges_platform_operator_id",
                schema: "platform_iam",
                table: "mfa_challenges",
                column: "platform_operator_id");

            migrationBuilder.CreateIndex(
                name: "ix_password_reset_tokens_platform_operator_id",
                schema: "platform_iam",
                table: "password_reset_tokens",
                column: "platform_operator_id");

            migrationBuilder.CreateIndex(
                name: "ix_password_reset_tokens_token_hash",
                schema: "platform_iam",
                table: "password_reset_tokens",
                column: "token_hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_platform_authorization_delegations_delegate_operator_id_sta",
                schema: "platform_iam",
                table: "platform_authorization_delegations",
                columns: new[] { "delegate_operator_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_platform_authorization_delegations_delegator_operator_id",
                schema: "platform_iam",
                table: "platform_authorization_delegations",
                column: "delegator_operator_id");

            migrationBuilder.CreateIndex(
                name: "ix_platform_operators_identity_user_id",
                schema: "platform_iam",
                table: "platform_operators",
                column: "identity_user_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_platform_operators_status",
                schema: "platform_iam",
                table: "platform_operators",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "ix_platform_permissions_code",
                schema: "platform_iam",
                table: "platform_permissions",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_platform_role_assignments_operator_id_status",
                schema: "platform_iam",
                table: "platform_role_assignments",
                columns: new[] { "operator_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_platform_role_assignments_role_id",
                schema: "platform_iam",
                table: "platform_role_assignments",
                column: "role_id");

            migrationBuilder.CreateIndex(
                name: "ix_platform_roles_code",
                schema: "platform_iam",
                table: "platform_roles",
                column: "code",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "auth_sessions",
                schema: "platform_iam");

            migrationBuilder.DropTable(
                name: "identity_user_claims",
                schema: "platform_iam");

            migrationBuilder.DropTable(
                name: "identity_user_logins",
                schema: "platform_iam");

            migrationBuilder.DropTable(
                name: "identity_user_tokens",
                schema: "platform_iam");

            migrationBuilder.DropTable(
                name: "mfa_challenges",
                schema: "platform_iam");

            migrationBuilder.DropTable(
                name: "password_reset_tokens",
                schema: "platform_iam");

            migrationBuilder.DropTable(
                name: "platform_authorization_delegations",
                schema: "platform_iam");

            migrationBuilder.DropTable(
                name: "platform_operators",
                schema: "platform_iam");

            migrationBuilder.DropTable(
                name: "platform_permissions",
                schema: "platform_iam");

            migrationBuilder.DropTable(
                name: "platform_role_assignments",
                schema: "platform_iam");

            migrationBuilder.DropTable(
                name: "platform_role_permissions",
                schema: "platform_iam");

            migrationBuilder.DropTable(
                name: "identity_users",
                schema: "platform_iam");

            migrationBuilder.DropTable(
                name: "platform_roles",
                schema: "platform_iam");
        }
    }
}
