using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinic.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAuthAuditLogs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "auth_audit_logs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    event_type = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false),
                    occurred_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    provider_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    account_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    customer_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    from_customer_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    to_customer_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    device_id = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: true),
                    session_id = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: true),
                    succeeded = table.Column<bool>(type: "bit", nullable: false),
                    failure_reason = table.Column<string>(type: "varchar(128)", unicode: false, maxLength: 128, nullable: true),
                    ip_address = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: true),
                    metadata_json = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_auth_audit_logs", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_auth_audit_logs_customer_id_occurred_at",
                table: "auth_audit_logs",
                columns: new[] { "customer_id", "occurred_at" });

            migrationBuilder.CreateIndex(
                name: "IX_auth_audit_logs_device_id_occurred_at",
                table: "auth_audit_logs",
                columns: new[] { "device_id", "occurred_at" });

            migrationBuilder.CreateIndex(
                name: "IX_auth_audit_logs_event_type_occurred_at",
                table: "auth_audit_logs",
                columns: new[] { "event_type", "occurred_at" });

            migrationBuilder.CreateIndex(
                name: "IX_auth_audit_logs_occurred_at",
                table: "auth_audit_logs",
                column: "occurred_at");

            migrationBuilder.CreateIndex(
                name: "IX_auth_audit_logs_provider_id_occurred_at",
                table: "auth_audit_logs",
                columns: new[] { "provider_id", "occurred_at" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "auth_audit_logs");
        }
    }
}
