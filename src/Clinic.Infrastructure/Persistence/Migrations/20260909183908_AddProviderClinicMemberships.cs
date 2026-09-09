using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinic.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddProviderClinicMemberships : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "provider_clinic_memberships",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    account_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    customer_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    provider_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    clinic_display_name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    sync_scope = table.Column<byte>(type: "tinyint", nullable: false),
                    scope_version = table.Column<int>(type: "int", nullable: false),
                    is_active = table.Column<bool>(type: "bit", nullable: false),
                    created_by_provider_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    updated_by_provider_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    deleted_by_provider_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    last_synced_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    last_modified_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_provider_clinic_memberships", x => x.id);
                    table.ForeignKey(
                        name: "FK_provider_clinic_memberships_provider",
                        column: x => x.provider_id,
                        principalTable: "providers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_provider_clinic_memberships_account_id",
                table: "provider_clinic_memberships",
                column: "account_id");

            migrationBuilder.CreateIndex(
                name: "IX_provider_clinic_memberships_provider_id",
                table: "provider_clinic_memberships",
                column: "provider_id");

            migrationBuilder.CreateIndex(
                name: "UX_provider_clinic_memberships_customer_provider",
                table: "provider_clinic_memberships",
                columns: new[] { "customer_id", "provider_id" },
                unique: true,
                filter: "([deleted_at] IS NULL)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "provider_clinic_memberships");
        }
    }
}
