using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinic.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOperatorAuthenticationState : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "operator_id",
                table: "provider_sessions",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "failed_login_attempts",
                table: "operators",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "last_successful_login_at",
                table: "operators",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "locked_until",
                table: "operators",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddUniqueConstraint(
                name: "AK_operators_customer_id_id",
                table: "operators",
                columns: new[] { "customer_id", "id" });

            migrationBuilder.CreateIndex(
                name: "IX_provider_sessions_customer_operator_revoked_at",
                table: "provider_sessions",
                columns: new[] { "customer_id", "operator_id", "revoked_at" });

            migrationBuilder.AddForeignKey(
                name: "FK_provider_sessions_operator_tenant",
                table: "provider_sessions",
                columns: new[] { "customer_id", "operator_id" },
                principalTable: "operators",
                principalColumns: new[] { "customer_id", "id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_provider_sessions_operator_tenant",
                table: "provider_sessions");

            migrationBuilder.DropIndex(
                name: "IX_provider_sessions_customer_operator_revoked_at",
                table: "provider_sessions");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_operators_customer_id_id",
                table: "operators");

            migrationBuilder.DropColumn(
                name: "operator_id",
                table: "provider_sessions");

            migrationBuilder.DropColumn(
                name: "failed_login_attempts",
                table: "operators");

            migrationBuilder.DropColumn(
                name: "last_successful_login_at",
                table: "operators");

            migrationBuilder.DropColumn(
                name: "locked_until",
                table: "operators");
        }
    }
}
