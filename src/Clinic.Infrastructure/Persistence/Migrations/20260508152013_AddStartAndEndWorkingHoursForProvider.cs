using System;
using Microsoft.EntityFrameworkCore.Migrations;
#nullable disable

namespace Clinic.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddStartAndEndWorkingHoursForProvider : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<TimeOnly>(
                name: "calendar_end_time",
                table: "providers",
                type: "time",
                nullable: false,
                defaultValue: new TimeOnly(18, 0, 0));

            migrationBuilder.AddColumn<TimeOnly>(
                name: "calendar_start_time",
                table: "providers",
                type: "time",
                nullable: false,
                defaultValue: new TimeOnly(8, 0, 0));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "calendar_end_time",
                table: "providers");

            migrationBuilder.DropColumn(
                name: "calendar_start_time",
                table: "providers");
        }
    }
}
