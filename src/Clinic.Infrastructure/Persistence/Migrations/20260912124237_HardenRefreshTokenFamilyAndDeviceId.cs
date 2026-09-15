using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinic.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class HardenRefreshTokenFamilyAndDeviceId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "device_id",
                table: "provider_refresh_tokens",
                type: "varchar(64)",
                unicode: false,
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "family_id",
                table: "provider_refresh_tokens",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            // Existing tokens become singleton families so reuse detection stays scoped.
            migrationBuilder.Sql(
                """
                UPDATE provider_refresh_tokens
                SET family_id = id
                WHERE family_id = '00000000-0000-0000-0000-000000000000';
                """);

            migrationBuilder.CreateIndex(
                name: "IX_provider_refresh_tokens_family_id_revoked_at",
                table: "provider_refresh_tokens",
                columns: new[] { "family_id", "revoked_at" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_provider_refresh_tokens_family_id_revoked_at",
                table: "provider_refresh_tokens");

            migrationBuilder.DropColumn(
                name: "device_id",
                table: "provider_refresh_tokens");

            migrationBuilder.DropColumn(
                name: "family_id",
                table: "provider_refresh_tokens");
        }
    }
}
