using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinic.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AttributeMobileSyncOutboxOperators : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "branch_id",
                table: "mobile_sync_outbox",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "operator_core_id",
                table: "mobile_sync_outbox",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "operator_id",
                table: "mobile_sync_outbox",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "operator_session_id",
                table: "mobile_sync_outbox",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_mobile_sync_outbox_customer_id_operator_id",
                table: "mobile_sync_outbox",
                columns: new[] { "customer_id", "operator_id" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_mobile_sync_outbox_operator_attribution",
                table: "mobile_sync_outbox",
                sql: "([operator_id] IS NULL AND [operator_core_id] IS NULL AND [operator_session_id] IS NULL) OR ([operator_id] IS NOT NULL AND [operator_core_id] IS NOT NULL AND [operator_core_id] <> N'' AND [operator_session_id] IS NOT NULL)");

            migrationBuilder.AddForeignKey(
                name: "FK_mobile_sync_outbox_operator_tenant",
                table: "mobile_sync_outbox",
                columns: new[] { "customer_id", "operator_id" },
                principalTable: "operators",
                principalColumns: new[] { "customer_id", "id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_mobile_sync_outbox_operator_tenant",
                table: "mobile_sync_outbox");

            migrationBuilder.DropIndex(
                name: "IX_mobile_sync_outbox_customer_id_operator_id",
                table: "mobile_sync_outbox");

            migrationBuilder.DropCheckConstraint(
                name: "CK_mobile_sync_outbox_operator_attribution",
                table: "mobile_sync_outbox");

            migrationBuilder.DropColumn(
                name: "branch_id",
                table: "mobile_sync_outbox");

            migrationBuilder.DropColumn(
                name: "operator_core_id",
                table: "mobile_sync_outbox");

            migrationBuilder.DropColumn(
                name: "operator_id",
                table: "mobile_sync_outbox");

            migrationBuilder.DropColumn(
                name: "operator_session_id",
                table: "mobile_sync_outbox");
        }
    }
}
