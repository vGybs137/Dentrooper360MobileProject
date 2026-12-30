using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinic.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOperatorsRolesAndRolePermissions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_providers_role",
                table: "providers");

            migrationBuilder.RenameTable(
                name: "roles",
                newName: "legacy_roles");

            migrationBuilder.Sql(
                """
                EXEC sp_rename N'PK_roles', N'PK_legacy_roles', N'OBJECT';
                EXEC sp_rename N'legacy_roles.UX_roles_normalized_name', N'UX_legacy_roles_normalized_name', N'INDEX';
                """);

            migrationBuilder.AddUniqueConstraint(
                name: "AK_providers_customer_id_id",
                table: "providers",
                columns: new[] { "customer_id", "id" });

            migrationBuilder.CreateTable(
                name: "roles",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    customer_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    core_id = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    last_synced_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    last_modified_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_roles", x => x.id);
                    table.UniqueConstraint("AK_roles_customer_id_id", x => new { x.customer_id, x.id });
                });

            migrationBuilder.CreateTable(
                name: "operators",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    customer_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    core_id = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    provider_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    username = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    display_name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    password = table.Column<string>(type: "varchar(max)", unicode: false, nullable: false),
                    role_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    can_manage_all_locations = table.Column<bool>(type: "bit", nullable: false),
                    can_manage_provider_locations = table.Column<bool>(type: "bit", nullable: false),
                    is_active = table.Column<bool>(type: "bit", nullable: false),
                    is_account_enabled = table.Column<bool>(type: "bit", nullable: false),
                    is_locked = table.Column<bool>(type: "bit", nullable: false),
                    has_expiry = table.Column<bool>(type: "bit", nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    last_synced_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    last_modified_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_operators", x => x.id);
                    table.ForeignKey(
                        name: "FK_operators_provider_tenant",
                        columns: x => new { x.customer_id, x.provider_id },
                        principalTable: "providers",
                        principalColumns: new[] { "customer_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_operators_role_tenant",
                        columns: x => new { x.customer_id, x.role_id },
                        principalTable: "roles",
                        principalColumns: new[] { "customer_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "role_permissions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    customer_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    role_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    permission_key = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    permission_context = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    is_allowed = table.Column<bool>(type: "bit", nullable: true),
                    last_synced_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    last_modified_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_role_permissions", x => x.id);
                    table.ForeignKey(
                        name: "FK_role_permissions_role_tenant",
                        columns: x => new { x.customer_id, x.role_id },
                        principalTable: "roles",
                        principalColumns: new[] { "customer_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "UX_roles_customer_id_core_id",
                table: "roles",
                columns: new[] { "customer_id", "core_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_operators_customer_id_provider_id",
                table: "operators",
                columns: new[] { "customer_id", "provider_id" });

            migrationBuilder.CreateIndex(
                name: "IX_operators_customer_id_role_id",
                table: "operators",
                columns: new[] { "customer_id", "role_id" });

            migrationBuilder.CreateIndex(
                name: "IX_operators_customer_id_username",
                table: "operators",
                columns: new[] { "customer_id", "username" });

            migrationBuilder.CreateIndex(
                name: "UX_operators_customer_id_core_id",
                table: "operators",
                columns: new[] { "customer_id", "core_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_role_permissions_customer_role_key_context",
                table: "role_permissions",
                columns: new[] { "customer_id", "role_id", "permission_key", "permission_context" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_providers_role",
                table: "providers",
                column: "role_id",
                principalTable: "legacy_roles",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_providers_role",
                table: "providers");

            migrationBuilder.DropTable(
                name: "operators");

            migrationBuilder.DropTable(
                name: "role_permissions");

            migrationBuilder.DropTable(
                name: "roles");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_providers_customer_id_id",
                table: "providers");

            migrationBuilder.Sql(
                """
                EXEC sp_rename N'PK_legacy_roles', N'PK_roles', N'OBJECT';
                EXEC sp_rename N'legacy_roles.UX_legacy_roles_normalized_name', N'UX_roles_normalized_name', N'INDEX';
                """);

            migrationBuilder.RenameTable(
                name: "legacy_roles",
                newName: "roles");

            migrationBuilder.AddForeignKey(
                name: "FK_providers_role",
                table: "providers",
                column: "role_id",
                principalTable: "roles",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
