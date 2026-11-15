using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinic.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddProviderRefreshTokens : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "provider_refresh_tokens",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    customer_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    provider_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    token_hash = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    revoked_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    replaced_by_token_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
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

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "provider_refresh_tokens");
        }
    }
}
