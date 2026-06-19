using System;
using Microsoft.EntityFrameworkCore.Migrations;
#nullable disable

namespace Clinic.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddLastSyncedAddFieldForPayments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "LastSyncedAt",
                table: "recalls",
                newName: "last_synced_at");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "last_synced_at",
                table: "payments",
                type: "datetimeoffset",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "last_synced_at",
                table: "payments");

            migrationBuilder.RenameColumn(
                name: "last_synced_at",
                table: "recalls",
                newName: "LastSyncedAt");
        }
    }
}
