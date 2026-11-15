using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinic.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCustomerDefaultCurrencies : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "customer_default_currencies",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    customer_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    currency_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    created_by_provider_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    updated_by_provider_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    deleted_by_provider_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    last_synced_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    last_modified_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_customer_default_currencies", x => x.id);
                    table.ForeignKey(
                        name: "FK_customer_default_currencies_created_by_provider",
                        column: x => x.created_by_provider_id,
                        principalTable: "providers",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_customer_default_currencies_currency",
                        column: x => x.currency_id,
                        principalTable: "currencies",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_customer_default_currencies_deleted_by_provider",
                        column: x => x.deleted_by_provider_id,
                        principalTable: "providers",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_customer_default_currencies_updated_by_provider",
                        column: x => x.updated_by_provider_id,
                        principalTable: "providers",
                        principalColumn: "id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_customer_default_currencies_created_by_provider_id",
                table: "customer_default_currencies",
                column: "created_by_provider_id");

            migrationBuilder.CreateIndex(
                name: "IX_customer_default_currencies_currency_id",
                table: "customer_default_currencies",
                column: "currency_id");

            migrationBuilder.CreateIndex(
                name: "IX_customer_default_currencies_deleted_by_provider_id",
                table: "customer_default_currencies",
                column: "deleted_by_provider_id");

            migrationBuilder.CreateIndex(
                name: "IX_customer_default_currencies_updated_by_provider_id",
                table: "customer_default_currencies",
                column: "updated_by_provider_id");

            migrationBuilder.CreateIndex(
                name: "UX_customer_default_currencies_customer_id",
                table: "customer_default_currencies",
                column: "customer_id",
                unique: true,
                filter: "([deleted_at] IS NULL)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "customer_default_currencies");
        }
    }
}
