using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinic.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RenameProviderSessionsToOperatorSessions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_provider_sessions_device_pairings",
                table: "provider_sessions");

            migrationBuilder.DropForeignKey(
                name: "FK_provider_sessions_operator_tenant",
                table: "provider_sessions");

            migrationBuilder.DropForeignKey(
                name: "FK_provider_sessions_provider",
                table: "provider_sessions");

            migrationBuilder.DropIndex(
                name: "IX_provider_sessions_customer_operator_revoked_at",
                table: "provider_sessions");

            migrationBuilder.DropIndex(
                name: "IX_provider_sessions_customer_provider_revoked_at",
                table: "provider_sessions");

            migrationBuilder.DropIndex(
                name: "IX_provider_sessions_device_pairing_id_revoked_at",
                table: "provider_sessions");

            migrationBuilder.DropIndex(
                name: "IX_provider_sessions_expires_at",
                table: "provider_sessions");

            migrationBuilder.DropIndex(
                name: "IX_provider_sessions_provider_id",
                table: "provider_sessions");

            migrationBuilder.DropIndex(
                name: "UX_provider_sessions_credential_hash",
                table: "provider_sessions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_provider_sessions_credential_hash_not_empty",
                table: "provider_sessions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_provider_sessions_lifetime_bounds",
                table: "provider_sessions");

            // Legacy clinical sessions without operator identity cannot be authorized.
            migrationBuilder.Sql(
                """
                DELETE FROM [provider_sessions]
                WHERE [operator_id] IS NULL
                   OR [operator_id] = '00000000-0000-0000-0000-000000000000';
                """);

            migrationBuilder.AlterColumn<Guid>(
                name: "operator_id",
                table: "provider_sessions",
                type: "uniqueidentifier",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.RenameTable(
                name: "provider_sessions",
                newName: "operator_sessions");

            migrationBuilder.DropPrimaryKey(
                name: "PK_provider_sessions",
                table: "operator_sessions");

            migrationBuilder.AddPrimaryKey(
                name: "PK_operator_sessions",
                table: "operator_sessions",
                column: "id");

            migrationBuilder.AddCheckConstraint(
                name: "CK_operator_sessions_credential_hash_not_empty",
                table: "operator_sessions",
                sql: "[credential_hash] <> ''");

            migrationBuilder.AddCheckConstraint(
                name: "CK_operator_sessions_lifetime_bounds",
                table: "operator_sessions",
                sql: "[expires_at] <= [absolute_expires_at] AND [absolute_expires_at] >= [created_at]");

            migrationBuilder.AddCheckConstraint(
                name: "CK_operator_sessions_operator_id_not_empty",
                table: "operator_sessions",
                sql: "[operator_id] <> '00000000-0000-0000-0000-000000000000'");

            migrationBuilder.CreateIndex(
                name: "IX_operator_sessions_customer_operator_revoked_at",
                table: "operator_sessions",
                columns: new[] { "customer_id", "operator_id", "revoked_at" });

            migrationBuilder.CreateIndex(
                name: "IX_operator_sessions_customer_provider_revoked_at",
                table: "operator_sessions",
                columns: new[] { "customer_id", "provider_id", "revoked_at" });

            migrationBuilder.CreateIndex(
                name: "IX_operator_sessions_device_pairing_id_revoked_at",
                table: "operator_sessions",
                columns: new[] { "device_pairing_id", "revoked_at" });

            migrationBuilder.CreateIndex(
                name: "IX_operator_sessions_expires_at",
                table: "operator_sessions",
                column: "expires_at");

            migrationBuilder.CreateIndex(
                name: "IX_operator_sessions_provider_id",
                table: "operator_sessions",
                column: "provider_id");

            migrationBuilder.CreateIndex(
                name: "UX_operator_sessions_credential_hash",
                table: "operator_sessions",
                column: "credential_hash",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_operator_sessions_device_pairings",
                table: "operator_sessions",
                column: "device_pairing_id",
                principalTable: "device_pairings",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_operator_sessions_operator_tenant",
                table: "operator_sessions",
                columns: new[] { "customer_id", "operator_id" },
                principalTable: "operators",
                principalColumns: new[] { "customer_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_operator_sessions_provider",
                table: "operator_sessions",
                column: "provider_id",
                principalTable: "providers",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_operator_sessions_device_pairings",
                table: "operator_sessions");

            migrationBuilder.DropForeignKey(
                name: "FK_operator_sessions_operator_tenant",
                table: "operator_sessions");

            migrationBuilder.DropForeignKey(
                name: "FK_operator_sessions_provider",
                table: "operator_sessions");

            migrationBuilder.DropIndex(
                name: "IX_operator_sessions_customer_operator_revoked_at",
                table: "operator_sessions");

            migrationBuilder.DropIndex(
                name: "IX_operator_sessions_customer_provider_revoked_at",
                table: "operator_sessions");

            migrationBuilder.DropIndex(
                name: "IX_operator_sessions_device_pairing_id_revoked_at",
                table: "operator_sessions");

            migrationBuilder.DropIndex(
                name: "IX_operator_sessions_expires_at",
                table: "operator_sessions");

            migrationBuilder.DropIndex(
                name: "IX_operator_sessions_provider_id",
                table: "operator_sessions");

            migrationBuilder.DropIndex(
                name: "UX_operator_sessions_credential_hash",
                table: "operator_sessions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_operator_sessions_credential_hash_not_empty",
                table: "operator_sessions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_operator_sessions_lifetime_bounds",
                table: "operator_sessions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_operator_sessions_operator_id_not_empty",
                table: "operator_sessions");

            migrationBuilder.DropPrimaryKey(
                name: "PK_operator_sessions",
                table: "operator_sessions");

            migrationBuilder.RenameTable(
                name: "operator_sessions",
                newName: "provider_sessions");

            migrationBuilder.AddPrimaryKey(
                name: "PK_provider_sessions",
                table: "provider_sessions",
                column: "id");

            migrationBuilder.AlterColumn<Guid>(
                name: "operator_id",
                table: "provider_sessions",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AddCheckConstraint(
                name: "CK_provider_sessions_credential_hash_not_empty",
                table: "provider_sessions",
                sql: "[credential_hash] <> ''");

            migrationBuilder.AddCheckConstraint(
                name: "CK_provider_sessions_lifetime_bounds",
                table: "provider_sessions",
                sql: "[expires_at] <= [absolute_expires_at] AND [absolute_expires_at] >= [created_at]");

            migrationBuilder.CreateIndex(
                name: "IX_provider_sessions_customer_operator_revoked_at",
                table: "provider_sessions",
                columns: new[] { "customer_id", "operator_id", "revoked_at" });

            migrationBuilder.CreateIndex(
                name: "IX_provider_sessions_customer_provider_revoked_at",
                table: "provider_sessions",
                columns: new[] { "customer_id", "provider_id", "revoked_at" });

            migrationBuilder.CreateIndex(
                name: "IX_provider_sessions_device_pairing_id_revoked_at",
                table: "provider_sessions",
                columns: new[] { "device_pairing_id", "revoked_at" });

            migrationBuilder.CreateIndex(
                name: "IX_provider_sessions_expires_at",
                table: "provider_sessions",
                column: "expires_at");

            migrationBuilder.CreateIndex(
                name: "IX_provider_sessions_provider_id",
                table: "provider_sessions",
                column: "provider_id");

            migrationBuilder.CreateIndex(
                name: "UX_provider_sessions_credential_hash",
                table: "provider_sessions",
                column: "credential_hash",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_provider_sessions_device_pairings",
                table: "provider_sessions",
                column: "device_pairing_id",
                principalTable: "device_pairings",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_provider_sessions_operator_tenant",
                table: "provider_sessions",
                columns: new[] { "customer_id", "operator_id" },
                principalTable: "operators",
                principalColumns: new[] { "customer_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_provider_sessions_provider",
                table: "provider_sessions",
                column: "provider_id",
                principalTable: "providers",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
