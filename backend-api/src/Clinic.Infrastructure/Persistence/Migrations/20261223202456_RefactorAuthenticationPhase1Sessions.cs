using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinic.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RefactorAuthenticationPhase1Sessions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "provider_refresh_tokens");

            // Legacy JWT-based refresh rows have no CoreSession/DeviceSession rows;
            // clear them before enforcing Phase 1 session foreign keys and check constraints.
            // Existing device_pairings registrations are preserved.
            migrationBuilder.Sql("DELETE FROM [session_refresh_tokens];");

            migrationBuilder.AddColumn<long>(
                name: "concurrency_version",
                table: "session_refresh_tokens",
                type: "bigint",
                nullable: false,
                defaultValue: 1L);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "consumed_at",
                table: "session_refresh_tokens",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "core_session_id",
                table: "session_refresh_tokens",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "device_pairing_id",
                table: "session_refresh_tokens",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "device_session_id",
                table: "session_refresh_tokens",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "installation_id",
                table: "session_refresh_tokens",
                type: "nvarchar(128)",
                maxLength: 128,
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "concurrency_version",
                table: "device_pairings",
                type: "bigint",
                nullable: false,
                defaultValue: 1L);

            migrationBuilder.CreateTable(
                name: "core_sessions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    customer_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    product_id = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    installation_id = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    last_activity_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    revoked_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    revocation_reason = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: true),
                    concurrency_version = table.Column<long>(type: "bigint", nullable: false, defaultValue: 1L)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_core_sessions", x => x.id);
                    table.CheckConstraint("CK_core_sessions_expires_at", "[expires_at] >= [created_at]");
                    table.CheckConstraint("CK_core_sessions_product_id_not_empty", "[product_id] <> ''");
                });

            migrationBuilder.CreateTable(
                name: "device_sessions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    device_pairing_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    customer_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    product_id = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    device_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    last_activity_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    revoked_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    revocation_reason = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: true),
                    concurrency_version = table.Column<long>(type: "bigint", nullable: false, defaultValue: 1L)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_device_sessions", x => x.id);
                    table.CheckConstraint("CK_device_sessions_expires_at", "[expires_at] >= [created_at]");
                    table.CheckConstraint("CK_device_sessions_product_id_not_empty", "[product_id] <> ''");
                    table.ForeignKey(
                        name: "FK_device_sessions_device_pairings",
                        column: x => x.device_pairing_id,
                        principalTable: "device_pairings",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "provider_sessions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    customer_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    provider_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    device_pairing_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    device_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    credential_hash = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    last_activity_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    absolute_expires_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    revoked_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    revocation_reason = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: true),
                    concurrency_version = table.Column<long>(type: "bigint", nullable: false, defaultValue: 1L)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_provider_sessions", x => x.id);
                    table.CheckConstraint("CK_provider_sessions_credential_hash_not_empty", "[credential_hash] <> ''");
                    table.CheckConstraint("CK_provider_sessions_lifetime_bounds", "[expires_at] <= [absolute_expires_at] AND [absolute_expires_at] >= [created_at]");
                    table.ForeignKey(
                        name: "FK_provider_sessions_device_pairings",
                        column: x => x.device_pairing_id,
                        principalTable: "device_pairings",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_provider_sessions_provider",
                        column: x => x.provider_id,
                        principalTable: "providers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "registration_recovery_credentials",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    device_pairing_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    customer_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    product_id = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    device_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    family_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    credential_hash = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    last_used_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    consumed_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    revoked_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    revocation_reason = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: true),
                    replaced_by_credential_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    concurrency_version = table.Column<long>(type: "bigint", nullable: false, defaultValue: 1L)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_registration_recovery_credentials", x => x.id);
                    table.CheckConstraint("CK_registration_recovery_credentials_expires_at", "[expires_at] >= [created_at]");
                    table.CheckConstraint("CK_registration_recovery_credentials_hash_not_empty", "[credential_hash] <> ''");
                    table.ForeignKey(
                        name: "FK_registration_recovery_credentials_device_pairings",
                        column: x => x.device_pairing_id,
                        principalTable: "device_pairings",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_session_refresh_tokens_core_session_id",
                table: "session_refresh_tokens",
                column: "core_session_id");

            migrationBuilder.CreateIndex(
                name: "IX_session_refresh_tokens_device_session_id",
                table: "session_refresh_tokens",
                column: "device_session_id");

            migrationBuilder.CreateIndex(
                name: "UX_session_refresh_tokens_active_session",
                table: "session_refresh_tokens",
                column: "session_id",
                unique: true,
                filter: "[revoked_at] IS NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_session_refresh_tokens_kind_binding",
                table: "session_refresh_tokens",
                sql: "([token_kind] = 'core_refresh' AND [core_session_id] IS NOT NULL AND [device_session_id] IS NULL AND [device_pairing_id] IS NULL AND [device_id] IS NULL) OR ([token_kind] = 'device_refresh' AND [device_session_id] IS NOT NULL AND [core_session_id] IS NULL AND [device_pairing_id] IS NOT NULL AND [device_id] IS NOT NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_session_refresh_tokens_token_hash_not_empty",
                table: "session_refresh_tokens",
                sql: "[token_hash] <> ''");

            migrationBuilder.CreateIndex(
                name: "IX_core_sessions_customer_product_revoked_at",
                table: "core_sessions",
                columns: new[] { "customer_id", "product_id", "revoked_at" });

            migrationBuilder.CreateIndex(
                name: "IX_core_sessions_expires_at",
                table: "core_sessions",
                column: "expires_at");

            migrationBuilder.CreateIndex(
                name: "IX_device_sessions_device_customer_revoked_at",
                table: "device_sessions",
                columns: new[] { "device_id", "customer_id", "revoked_at" });

            migrationBuilder.CreateIndex(
                name: "IX_device_sessions_device_pairing_id_revoked_at",
                table: "device_sessions",
                columns: new[] { "device_pairing_id", "revoked_at" });

            migrationBuilder.CreateIndex(
                name: "IX_device_sessions_expires_at",
                table: "device_sessions",
                column: "expires_at");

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

            migrationBuilder.CreateIndex(
                name: "IX_registration_recovery_credentials_customer_device",
                table: "registration_recovery_credentials",
                columns: new[] { "customer_id", "device_id" });

            migrationBuilder.CreateIndex(
                name: "IX_registration_recovery_credentials_family_id_revoked_at",
                table: "registration_recovery_credentials",
                columns: new[] { "family_id", "revoked_at" });

            migrationBuilder.CreateIndex(
                name: "UX_registration_recovery_credentials_active_registration",
                table: "registration_recovery_credentials",
                column: "device_pairing_id",
                unique: true,
                filter: "[revoked_at] IS NULL");

            migrationBuilder.CreateIndex(
                name: "UX_registration_recovery_credentials_credential_hash",
                table: "registration_recovery_credentials",
                column: "credential_hash",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_session_refresh_tokens_core_sessions",
                table: "session_refresh_tokens",
                column: "core_session_id",
                principalTable: "core_sessions",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_session_refresh_tokens_device_sessions",
                table: "session_refresh_tokens",
                column: "device_session_id",
                principalTable: "device_sessions",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_session_refresh_tokens_core_sessions",
                table: "session_refresh_tokens");

            migrationBuilder.DropForeignKey(
                name: "FK_session_refresh_tokens_device_sessions",
                table: "session_refresh_tokens");

            migrationBuilder.DropTable(
                name: "core_sessions");

            migrationBuilder.DropTable(
                name: "device_sessions");

            migrationBuilder.DropTable(
                name: "provider_sessions");

            migrationBuilder.DropTable(
                name: "registration_recovery_credentials");

            migrationBuilder.DropIndex(
                name: "IX_session_refresh_tokens_core_session_id",
                table: "session_refresh_tokens");

            migrationBuilder.DropIndex(
                name: "IX_session_refresh_tokens_device_session_id",
                table: "session_refresh_tokens");

            migrationBuilder.DropIndex(
                name: "UX_session_refresh_tokens_active_session",
                table: "session_refresh_tokens");

            migrationBuilder.DropCheckConstraint(
                name: "CK_session_refresh_tokens_kind_binding",
                table: "session_refresh_tokens");

            migrationBuilder.DropCheckConstraint(
                name: "CK_session_refresh_tokens_token_hash_not_empty",
                table: "session_refresh_tokens");

            migrationBuilder.DropColumn(
                name: "concurrency_version",
                table: "session_refresh_tokens");

            migrationBuilder.DropColumn(
                name: "consumed_at",
                table: "session_refresh_tokens");

            migrationBuilder.DropColumn(
                name: "core_session_id",
                table: "session_refresh_tokens");

            migrationBuilder.DropColumn(
                name: "device_pairing_id",
                table: "session_refresh_tokens");

            migrationBuilder.DropColumn(
                name: "device_session_id",
                table: "session_refresh_tokens");

            migrationBuilder.DropColumn(
                name: "installation_id",
                table: "session_refresh_tokens");

            migrationBuilder.DropColumn(
                name: "concurrency_version",
                table: "device_pairings");

            migrationBuilder.CreateTable(
                name: "provider_refresh_tokens",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    provider_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    replaced_by_token_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    customer_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    device_id = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: true),
                    expires_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    family_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    revoked_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    token_hash = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_provider_refresh_tokens", x => x.id);
                    table.ForeignKey(
                        name: "FK_provider_refresh_tokens_provider",
                        column: x => x.provider_id,
                        principalTable: "providers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_provider_refresh_tokens_replaced_by",
                        column: x => x.replaced_by_token_id,
                        principalTable: "provider_refresh_tokens",
                        principalColumn: "id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_provider_refresh_tokens_family_id_revoked_at",
                table: "provider_refresh_tokens",
                columns: new[] { "family_id", "revoked_at" });

            migrationBuilder.CreateIndex(
                name: "IX_provider_refresh_tokens_provider_id_revoked_at",
                table: "provider_refresh_tokens",
                columns: new[] { "provider_id", "revoked_at" });

            migrationBuilder.CreateIndex(
                name: "IX_provider_refresh_tokens_replaced_by_token_id",
                table: "provider_refresh_tokens",
                column: "replaced_by_token_id");

            migrationBuilder.CreateIndex(
                name: "UX_provider_refresh_tokens_token_hash",
                table: "provider_refresh_tokens",
                column: "token_hash",
                unique: true);
        }
    }
}
