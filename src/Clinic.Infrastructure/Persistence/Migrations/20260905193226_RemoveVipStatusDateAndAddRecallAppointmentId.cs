using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinic.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RemoveVipStatusDateAndAddRecallAppointmentId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "vip_status_date",
                table: "patients");

            migrationBuilder.AddColumn<Guid>(
                name: "appointment_id",
                table: "recalls",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_recalls_appointment_id",
                table: "recalls",
                column: "appointment_id");

            migrationBuilder.AddForeignKey(
                name: "FK_recalls_appointment",
                table: "recalls",
                column: "appointment_id",
                principalTable: "appointments",
                principalColumn: "id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_recalls_appointment",
                table: "recalls");

            migrationBuilder.DropIndex(
                name: "IX_recalls_appointment_id",
                table: "recalls");

            migrationBuilder.DropColumn(
                name: "appointment_id",
                table: "recalls");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "vip_status_date",
                table: "patients",
                type: "datetimeoffset",
                nullable: true);
        }
    }
}
