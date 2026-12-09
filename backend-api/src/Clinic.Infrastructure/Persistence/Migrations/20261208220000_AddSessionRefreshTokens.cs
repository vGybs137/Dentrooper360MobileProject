using Clinic.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinic.Infrastructure.Persistence.Migrations;

[DbContext(typeof(ClinicDbContext))]
[Migration("20261208220000_AddSessionRefreshTokens")]
public partial class AddSessionRefreshTokens : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "session_refresh_tokens",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                token_kind = table.Column<string>(type: "varchar(32)", unicode: false, maxLength: 32, nullable: false),
                customer_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                product_id = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                device_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                session_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                token_hash = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false),
                expires_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                revoked_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                replaced_by_token_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_session_refresh_tokens", x => x.id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_session_refresh_tokens_session_id_revoked_at",
            table: "session_refresh_tokens",
            columns: new[] { "session_id", "revoked_at" });

        migrationBuilder.CreateIndex(
            name: "UX_session_refresh_tokens_token_hash",
            table: "session_refresh_tokens",
            column: "token_hash",
            unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "session_refresh_tokens");
    }
}
