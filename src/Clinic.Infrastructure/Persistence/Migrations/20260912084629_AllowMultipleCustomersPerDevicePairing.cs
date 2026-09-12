using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinic.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AllowMultipleCustomersPerDevicePairing : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_device_pairings_api_key_hash",
                table: "device_pairings");

            migrationBuilder.DropIndex(
                name: "UX_device_pairings_device_id",
                table: "device_pairings");

            migrationBuilder.CreateIndex(
                name: "UX_device_pairings_api_key_hash_customer_id",
                table: "device_pairings",
                columns: new[] { "api_key_hash", "customer_id" },
                unique: true,
                filter: "[customer_id] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_device_pairings_device_id_customer_id",
                table: "device_pairings",
                columns: new[] { "device_id", "customer_id" },
                unique: true,
                filter: "[customer_id] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_device_pairings_device_id_unpaired",
                table: "device_pairings",
                column: "device_id",
                unique: true,
                filter: "[customer_id] IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_device_pairings_api_key_hash_customer_id",
                table: "device_pairings");

            migrationBuilder.DropIndex(
                name: "UX_device_pairings_device_id_customer_id",
                table: "device_pairings");

            migrationBuilder.DropIndex(
                name: "UX_device_pairings_device_id_unpaired",
                table: "device_pairings");

            migrationBuilder.CreateIndex(
                name: "UX_device_pairings_api_key_hash",
                table: "device_pairings",
                column: "api_key_hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_device_pairings_device_id",
                table: "device_pairings",
                column: "device_id",
                unique: true);
        }
    }
}
