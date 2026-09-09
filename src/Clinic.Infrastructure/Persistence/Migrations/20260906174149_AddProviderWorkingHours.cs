using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinic.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddProviderWorkingHours : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "provider_working_hours",
                columns: table => new
                {
                    id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    core_id = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    customer_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    provider_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    day_of_week = table.Column<byte>(type: "tinyint", nullable: false),
                    start_hour = table.Column<TimeOnly>(type: "time", nullable: false),
                    end_hour = table.Column<TimeOnly>(type: "time", nullable: false),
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
                    table.PrimaryKey("PK_provider_working_hours", x => x.id);
                    table.ForeignKey(
                        name: "FK_provider_working_hours_created_by_provider",
                        column: x => x.created_by_provider_id,
                        principalTable: "providers",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_provider_working_hours_deleted_by_provider",
                        column: x => x.deleted_by_provider_id,
                        principalTable: "providers",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_provider_working_hours_provider",
                        column: x => x.provider_id,
                        principalTable: "providers",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_provider_working_hours_updated_by_provider",
                        column: x => x.updated_by_provider_id,
                        principalTable: "providers",
                        principalColumn: "id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_provider_working_hours_created_by_provider_id",
                table: "provider_working_hours",
                column: "created_by_provider_id");

            migrationBuilder.CreateIndex(
                name: "IX_provider_working_hours_deleted_by_provider_id",
                table: "provider_working_hours",
                column: "deleted_by_provider_id");

            migrationBuilder.CreateIndex(
                name: "IX_provider_working_hours_updated_by_provider_id",
                table: "provider_working_hours",
                column: "updated_by_provider_id");

            migrationBuilder.CreateIndex(
                name: "UX_provider_working_hours_customer_id_core_id",
                table: "provider_working_hours",
                columns: new[] { "customer_id", "core_id" },
                unique: true,
                filter: "([core_id] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "UX_provider_working_hours_provider_id_day_of_week",
                table: "provider_working_hours",
                columns: new[] { "provider_id", "day_of_week" },
                unique: true,
                filter: "([deleted_at] IS NULL)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "provider_working_hours");
        }
    }
}
