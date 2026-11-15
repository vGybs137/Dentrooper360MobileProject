using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Clinic.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRolesAndProviderRoleId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "roles",
                columns: table => new
                {
                    id = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    normalized_name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    sync_scope = table.Column<byte>(type: "tinyint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_roles", x => x.id);
                });

            migrationBuilder.InsertData(
                table: "roles",
                columns: new[] { "id", "name", "normalized_name", "sync_scope" },
                values: new object[,]
                {
                    { "admin", "Admin", "ADMIN", (byte)0 },
                    { "admit", "Admit", "ADMIT", (byte)0 },
                    { "provider", "Provider", "PROVIDER", (byte)1 },
                    { "reception", "Reception", "RECEPTION", (byte)0 }
                });

            migrationBuilder.CreateIndex(
                name: "UX_roles_normalized_name",
                table: "roles",
                column: "normalized_name",
                unique: true);

            migrationBuilder.AddColumn<string>(
                name: "role_id",
                table: "providers",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "reception");

            migrationBuilder.UpdateData(
                table: "providers",
                keyColumn: "id",
                keyValue: "00000000-0000-0000-0000-000000000000@0",
                column: "role_id",
                value: "admin");

            migrationBuilder.CreateIndex(
                name: "IX_providers_role_id",
                table: "providers",
                column: "role_id");

            migrationBuilder.AddForeignKey(
                name: "FK_providers_role",
                table: "providers",
                column: "role_id",
                principalTable: "roles",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.DropColumn(
                name: "working_hours_end",
                table: "providers");

            migrationBuilder.DropColumn(
                name: "working_hours_start",
                table: "providers");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_providers_role",
                table: "providers");

            migrationBuilder.DropIndex(
                name: "IX_providers_role_id",
                table: "providers");

            migrationBuilder.DropColumn(
                name: "role_id",
                table: "providers");

            migrationBuilder.DropTable(
                name: "roles");

            migrationBuilder.AddColumn<TimeOnly>(
                name: "working_hours_end",
                table: "providers",
                type: "time",
                nullable: false,
                defaultValue: new TimeOnly(0, 0, 0));

            migrationBuilder.AddColumn<TimeOnly>(
                name: "working_hours_start",
                table: "providers",
                type: "time",
                nullable: false,
                defaultValue: new TimeOnly(0, 0, 0));

            migrationBuilder.UpdateData(
                table: "providers",
                keyColumn: "id",
                keyValue: "00000000-0000-0000-0000-000000000000@0",
                columns: new[] { "working_hours_end", "working_hours_start" },
                values: new object[] { new TimeOnly(23, 59, 0), new TimeOnly(0, 0, 0) });
        }
    }
}
