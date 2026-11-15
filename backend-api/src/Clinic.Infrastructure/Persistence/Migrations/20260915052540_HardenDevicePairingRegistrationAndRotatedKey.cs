using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinic.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class HardenDevicePairingRegistrationAndRotatedKey : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "registration_key_hash",
                table: "device_pairings",
                type: "varchar(64)",
                unicode: false,
                maxLength: 64,
                nullable: true);

            migrationBuilder.Sql(
                """
                UPDATE device_pairings
                SET registration_key_hash = api_key_hash
                WHERE registration_key_hash IS NULL;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_device_pairings_registration_key_hash",
                table: "device_pairings",
                column: "registration_key_hash");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_device_pairings_registration_key_hash",
                table: "device_pairings");

            migrationBuilder.DropColumn(
                name: "registration_key_hash",
                table: "device_pairings");
        }
    }
}
