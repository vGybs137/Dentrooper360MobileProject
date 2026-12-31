using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinic.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAuthAuditOperatorId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "operator_id",
                table: "auth_audit_logs",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_auth_audit_logs_operator_id_occurred_at",
                table: "auth_audit_logs",
                columns: new[] { "operator_id", "occurred_at" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_auth_audit_logs_operator_id_occurred_at",
                table: "auth_audit_logs");

            migrationBuilder.DropColumn(
                name: "operator_id",
                table: "auth_audit_logs");
        }
    }
}
