using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinic.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class FreezeClaimedOutboxPayloads : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "claimed_payload",
                table: "mobile_sync_outbox",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "UX_mobile_sync_outbox_pending_entity",
                table: "mobile_sync_outbox",
                columns: new[] { "customer_id", "entity_type", "entity_id" },
                unique: true,
                filter: "[status] = 0");

            migrationBuilder.CreateIndex(
                name: "UX_mobile_sync_outbox_processing_entity",
                table: "mobile_sync_outbox",
                columns: new[] { "customer_id", "entity_type", "entity_id" },
                unique: true,
                filter: "[status] = 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_mobile_sync_outbox_pending_entity",
                table: "mobile_sync_outbox");

            migrationBuilder.DropIndex(
                name: "UX_mobile_sync_outbox_processing_entity",
                table: "mobile_sync_outbox");

            migrationBuilder.DropColumn(
                name: "claimed_payload",
                table: "mobile_sync_outbox");
        }
    }
}
