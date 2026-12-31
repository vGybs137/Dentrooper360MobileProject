using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinic.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class HardenOperatorSessionTenantRelationships : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_operator_sessions_device_pairings",
                table: "operator_sessions");

            migrationBuilder.DropForeignKey(
                name: "FK_operator_sessions_provider",
                table: "operator_sessions");

            migrationBuilder.DropIndex(
                name: "IX_operator_sessions_provider_id",
                table: "operator_sessions");

            migrationBuilder.AddColumn<Guid>(
                name: "principal_customer_id",
                table: "device_pairings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.Sql(
                """
                UPDATE [device_pairings]
                SET [principal_customer_id] = ISNULL([customer_id], '00000000-0000-0000-0000-000000000000');
                """);

            migrationBuilder.AlterColumn<Guid>(
                name: "principal_customer_id",
                table: "device_pairings",
                type: "uniqueidentifier",
                nullable: false);

            migrationBuilder.AddCheckConstraint(
                name: "CK_device_pairings_principal_customer_id",
                table: "device_pairings",
                sql: "[principal_customer_id] = ISNULL([customer_id], '00000000-0000-0000-0000-000000000000')");

            migrationBuilder.AddUniqueConstraint(
                name: "AK_device_pairings_id_principal_customer_id_device_id",
                table: "device_pairings",
                columns: new[] { "id", "principal_customer_id", "device_id" });

            migrationBuilder.CreateIndex(
                name: "IX_operator_sessions_device_pairing_id_customer_id_device_id",
                table: "operator_sessions",
                columns: new[] { "device_pairing_id", "customer_id", "device_id" });

            migrationBuilder.AddForeignKey(
                name: "FK_operator_sessions_pairing_tenant_device",
                table: "operator_sessions",
                columns: new[] { "device_pairing_id", "customer_id", "device_id" },
                principalTable: "device_pairings",
                principalColumns: new[] { "id", "principal_customer_id", "device_id" },
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_operator_sessions_provider_tenant",
                table: "operator_sessions",
                columns: new[] { "customer_id", "provider_id" },
                principalTable: "providers",
                principalColumns: new[] { "customer_id", "id" },
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_operator_sessions_pairing_tenant_device",
                table: "operator_sessions");

            migrationBuilder.DropForeignKey(
                name: "FK_operator_sessions_provider_tenant",
                table: "operator_sessions");

            migrationBuilder.DropIndex(
                name: "IX_operator_sessions_device_pairing_id_customer_id_device_id",
                table: "operator_sessions");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_device_pairings_id_principal_customer_id_device_id",
                table: "device_pairings");

            migrationBuilder.DropCheckConstraint(
                name: "CK_device_pairings_principal_customer_id",
                table: "device_pairings");

            migrationBuilder.DropColumn(
                name: "principal_customer_id",
                table: "device_pairings");

            migrationBuilder.CreateIndex(
                name: "IX_operator_sessions_provider_id",
                table: "operator_sessions",
                column: "provider_id");

            migrationBuilder.AddForeignKey(
                name: "FK_operator_sessions_device_pairings",
                table: "operator_sessions",
                column: "device_pairing_id",
                principalTable: "device_pairings",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_operator_sessions_provider",
                table: "operator_sessions",
                column: "provider_id",
                principalTable: "providers",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
