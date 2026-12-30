using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cohesio.People.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialPeople : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "people");

            migrationBuilder.CreateTable(
                name: "idempotency_records",
                schema: "people",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    key = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    scope = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    scope_id = table.Column<Guid>(type: "uuid", nullable: true),
                    operation_name = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    request_hash = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    hash_algorithm = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    response = table.Column<string>(type: "text", nullable: true),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    completed_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    expires_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    failure_code = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_idempotency_records", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "inbox_messages",
                schema: "people",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    consumer_name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    message_id = table.Column<Guid>(type: "uuid", nullable: false),
                    message_type = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    schema_version = table.Column<int>(type: "integer", nullable: false),
                    received_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    processed_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    error = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_inbox_messages", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "instructor_profiles",
                schema: "people",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    academy_id = table.Column<Guid>(type: "uuid", nullable: false),
                    person_id = table.Column<Guid>(type: "uuid", nullable: false),
                    headline = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    biography = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    qualifications = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    areas_of_expertise = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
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
                    table.PrimaryKey("pk_instructor_profiles", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "outbox_messages",
                schema: "people",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    message_type = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    schema_version = table.Column<int>(type: "integer", nullable: false),
                    payload = table.Column<string>(type: "text", nullable: false),
                    occurred_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    correlation_id = table.Column<Guid>(type: "uuid", nullable: true),
                    causation_id = table.Column<Guid>(type: "uuid", nullable: true),
                    status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    attempt_count = table.Column<int>(type: "integer", nullable: false),
                    next_attempt_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    last_attempt_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    last_error = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    claimed_by = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    lease_expires_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    dispatched_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_outbox_messages", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "person_account_associations",
                schema: "people",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    academy_id = table.Column<Guid>(type: "uuid", nullable: false),
                    person_id = table.Column<Guid>(type: "uuid", nullable: false),
                    academy_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    associated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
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
                    table.PrimaryKey("pk_person_account_associations", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "persons",
                schema: "people",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    academy_id = table.Column<Guid>(type: "uuid", nullable: false),
                    first_name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    last_name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    phone = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    avatar_url = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    concurrency_version = table.Column<long>(type: "bigint", nullable: false),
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
                    table.PrimaryKey("pk_persons", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "student_profiles",
                schema: "people",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    academy_id = table.Column<Guid>(type: "uuid", nullable: false),
                    person_id = table.Column<Guid>(type: "uuid", nullable: false),
                    education_level = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    bio = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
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
                    table.PrimaryKey("pk_student_profiles", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_idempotency_records_expires_at_utc",
                schema: "people",
                table: "idempotency_records",
                column: "expires_at_utc");

            migrationBuilder.CreateIndex(
                name: "ix_idempotency_records_key_scope_scope_id_operation_name",
                schema: "people",
                table: "idempotency_records",
                columns: new[] { "key", "scope", "scope_id", "operation_name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_inbox_messages_consumer_name_message_id",
                schema: "people",
                table: "inbox_messages",
                columns: new[] { "consumer_name", "message_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_inbox_messages_status",
                schema: "people",
                table: "inbox_messages",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "ix_instructor_profiles_person_id",
                schema: "people",
                table: "instructor_profiles",
                column: "person_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_outbox_messages_created_at_utc",
                schema: "people",
                table: "outbox_messages",
                column: "created_at_utc");

            migrationBuilder.CreateIndex(
                name: "ix_outbox_messages_status_lease_expires_at_utc",
                schema: "people",
                table: "outbox_messages",
                columns: new[] { "status", "lease_expires_at_utc" });

            migrationBuilder.CreateIndex(
                name: "ix_outbox_messages_status_next_attempt_at_utc",
                schema: "people",
                table: "outbox_messages",
                columns: new[] { "status", "next_attempt_at_utc" });

            migrationBuilder.CreateIndex(
                name: "ix_person_account_associations_academy_id_academy_account_id",
                schema: "people",
                table: "person_account_associations",
                columns: new[] { "academy_id", "academy_account_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_person_account_associations_academy_id_person_id",
                schema: "people",
                table: "person_account_associations",
                columns: new[] { "academy_id", "person_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_persons_academy_id_email",
                schema: "people",
                table: "persons",
                columns: new[] { "academy_id", "email" });

            migrationBuilder.CreateIndex(
                name: "ix_student_profiles_person_id",
                schema: "people",
                table: "student_profiles",
                column: "person_id",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "idempotency_records",
                schema: "people");

            migrationBuilder.DropTable(
                name: "inbox_messages",
                schema: "people");

            migrationBuilder.DropTable(
                name: "instructor_profiles",
                schema: "people");

            migrationBuilder.DropTable(
                name: "outbox_messages",
                schema: "people");

            migrationBuilder.DropTable(
                name: "person_account_associations",
                schema: "people");

            migrationBuilder.DropTable(
                name: "persons",
                schema: "people");

            migrationBuilder.DropTable(
                name: "student_profiles",
                schema: "people");
        }
    }
}
