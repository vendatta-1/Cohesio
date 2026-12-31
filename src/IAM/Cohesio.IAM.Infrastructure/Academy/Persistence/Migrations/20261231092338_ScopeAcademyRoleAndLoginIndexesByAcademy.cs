using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cohesio.IAM.Infrastructure.Academy.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ScopeAcademyRoleAndLoginIndexesByAcademy : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_roles_code",
                schema: "academy_iam",
                table: "roles");

            migrationBuilder.DropIndex(
                name: "ix_accounts_normalized_login_identifier",
                schema: "academy_iam",
                table: "accounts");

            migrationBuilder.CreateIndex(
                name: "ix_roles_academy_id_code",
                schema: "academy_iam",
                table: "roles",
                columns: new[] { "academy_id", "code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_accounts_academy_id_normalized_login_identifier",
                schema: "academy_iam",
                table: "accounts",
                columns: new[] { "academy_id", "normalized_login_identifier" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_roles_academy_id_code",
                schema: "academy_iam",
                table: "roles");

            migrationBuilder.DropIndex(
                name: "ix_accounts_academy_id_normalized_login_identifier",
                schema: "academy_iam",
                table: "accounts");

            migrationBuilder.CreateIndex(
                name: "ix_roles_code",
                schema: "academy_iam",
                table: "roles",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_accounts_normalized_login_identifier",
                schema: "academy_iam",
                table: "accounts",
                column: "normalized_login_identifier",
                unique: true);
        }
    }
}
