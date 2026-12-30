using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cohesio.Catalog.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCatalog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "catalog");

            migrationBuilder.CreateTable(
                name: "content_blocks",
                schema: "catalog",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    academy_id = table.Column<Guid>(type: "uuid", nullable: false),
                    lesson_id = table.Column<Guid>(type: "uuid", nullable: false),
                    block_type = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    text_content = table.Column<string>(type: "text", nullable: true),
                    media_url = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    sort_order = table.Column<int>(type: "integer", nullable: false),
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
                    table.PrimaryKey("pk_content_blocks", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "course_categories",
                schema: "catalog",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    academy_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    slug = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    parent_category_id = table.Column<Guid>(type: "uuid", nullable: true),
                    sort_order = table.Column<int>(type: "integer", nullable: false),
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
                    table.PrimaryKey("pk_course_categories", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "course_versions",
                schema: "catalog",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    academy_id = table.Column<Guid>(type: "uuid", nullable: false),
                    course_id = table.Column<Guid>(type: "uuid", nullable: false),
                    version_number = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    change_summary = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    published_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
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
                    table.PrimaryKey("pk_course_versions", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "courses",
                schema: "catalog",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    academy_id = table.Column<Guid>(type: "uuid", nullable: false),
                    title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    slug = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    summary = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    description = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: true),
                    thumbnail_url = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    category_id = table.Column<Guid>(type: "uuid", nullable: true),
                    difficulty_level = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    language_code = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    visibility = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    active_published_version_id = table.Column<Guid>(type: "uuid", nullable: true),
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
                    table.PrimaryKey("pk_courses", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "curriculum_lessons",
                schema: "catalog",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    academy_id = table.Column<Guid>(type: "uuid", nullable: false),
                    course_version_id = table.Column<Guid>(type: "uuid", nullable: false),
                    section_id = table.Column<Guid>(type: "uuid", nullable: false),
                    title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    summary = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    estimated_duration_minutes = table.Column<int>(type: "integer", nullable: true),
                    is_previewable = table.Column<bool>(type: "boolean", nullable: false),
                    sort_order = table.Column<int>(type: "integer", nullable: false),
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
                    table.PrimaryKey("pk_curriculum_lessons", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "curriculum_sections",
                schema: "catalog",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    academy_id = table.Column<Guid>(type: "uuid", nullable: false),
                    course_version_id = table.Column<Guid>(type: "uuid", nullable: false),
                    title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    summary = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    sort_order = table.Column<int>(type: "integer", nullable: false),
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
                    table.PrimaryKey("pk_curriculum_sections", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "idempotency_records",
                schema: "catalog",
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
                schema: "catalog",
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
                name: "learning_outcomes",
                schema: "catalog",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    academy_id = table.Column<Guid>(type: "uuid", nullable: false),
                    course_version_id = table.Column<Guid>(type: "uuid", nullable: false),
                    statement = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    sort_order = table.Column<int>(type: "integer", nullable: false),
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
                    table.PrimaryKey("pk_learning_outcomes", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "outbox_messages",
                schema: "catalog",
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

            migrationBuilder.CreateIndex(
                name: "ix_content_blocks_lesson_id_sort_order",
                schema: "catalog",
                table: "content_blocks",
                columns: new[] { "lesson_id", "sort_order" });

            migrationBuilder.CreateIndex(
                name: "ix_course_categories_academy_id_slug",
                schema: "catalog",
                table: "course_categories",
                columns: new[] { "academy_id", "slug" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_course_versions_course_id_version_number",
                schema: "catalog",
                table: "course_versions",
                columns: new[] { "course_id", "version_number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_courses_academy_id_slug",
                schema: "catalog",
                table: "courses",
                columns: new[] { "academy_id", "slug" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_curriculum_lessons_course_version_id_section_id_sort_order",
                schema: "catalog",
                table: "curriculum_lessons",
                columns: new[] { "course_version_id", "section_id", "sort_order" });

            migrationBuilder.CreateIndex(
                name: "ix_curriculum_sections_course_version_id_sort_order",
                schema: "catalog",
                table: "curriculum_sections",
                columns: new[] { "course_version_id", "sort_order" });

            migrationBuilder.CreateIndex(
                name: "ix_idempotency_records_expires_at_utc",
                schema: "catalog",
                table: "idempotency_records",
                column: "expires_at_utc");

            migrationBuilder.CreateIndex(
                name: "ix_idempotency_records_key_scope_scope_id_operation_name",
                schema: "catalog",
                table: "idempotency_records",
                columns: new[] { "key", "scope", "scope_id", "operation_name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_inbox_messages_consumer_name_message_id",
                schema: "catalog",
                table: "inbox_messages",
                columns: new[] { "consumer_name", "message_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_inbox_messages_status",
                schema: "catalog",
                table: "inbox_messages",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "ix_learning_outcomes_course_version_id_sort_order",
                schema: "catalog",
                table: "learning_outcomes",
                columns: new[] { "course_version_id", "sort_order" });

            migrationBuilder.CreateIndex(
                name: "ix_outbox_messages_created_at_utc",
                schema: "catalog",
                table: "outbox_messages",
                column: "created_at_utc");

            migrationBuilder.CreateIndex(
                name: "ix_outbox_messages_status_lease_expires_at_utc",
                schema: "catalog",
                table: "outbox_messages",
                columns: new[] { "status", "lease_expires_at_utc" });

            migrationBuilder.CreateIndex(
                name: "ix_outbox_messages_status_next_attempt_at_utc",
                schema: "catalog",
                table: "outbox_messages",
                columns: new[] { "status", "next_attempt_at_utc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "content_blocks",
                schema: "catalog");

            migrationBuilder.DropTable(
                name: "course_categories",
                schema: "catalog");

            migrationBuilder.DropTable(
                name: "course_versions",
                schema: "catalog");

            migrationBuilder.DropTable(
                name: "courses",
                schema: "catalog");

            migrationBuilder.DropTable(
                name: "curriculum_lessons",
                schema: "catalog");

            migrationBuilder.DropTable(
                name: "curriculum_sections",
                schema: "catalog");

            migrationBuilder.DropTable(
                name: "idempotency_records",
                schema: "catalog");

            migrationBuilder.DropTable(
                name: "inbox_messages",
                schema: "catalog");

            migrationBuilder.DropTable(
                name: "learning_outcomes",
                schema: "catalog");

            migrationBuilder.DropTable(
                name: "outbox_messages",
                schema: "catalog");
        }
    }
}
