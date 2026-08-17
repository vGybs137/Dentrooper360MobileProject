using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinic.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLastModifiedAt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "last_modified_at",
                table: "titles",
                type: "datetimeoffset",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "last_modified_at",
                table: "services",
                type: "datetimeoffset",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "last_modified_at",
                table: "service_statuses",
                type: "datetimeoffset",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "last_modified_at",
                table: "recalls",
                type: "datetimeoffset",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "last_modified_at",
                table: "providers",
                type: "datetimeoffset",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "last_modified_at",
                table: "persons",
                type: "datetimeoffset",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "last_modified_at",
                table: "payments",
                type: "datetimeoffset",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "last_modified_at",
                table: "payment_types",
                type: "datetimeoffset",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "last_modified_at",
                table: "payment_statuses",
                type: "datetimeoffset",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "last_modified_at",
                table: "payment_methods",
                type: "datetimeoffset",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "last_modified_at",
                table: "patients",
                type: "datetimeoffset",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "last_modified_at",
                table: "locations",
                type: "datetimeoffset",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "last_modified_at",
                table: "genders",
                type: "datetimeoffset",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "last_modified_at",
                table: "currencies",
                type: "datetimeoffset",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "last_modified_at",
                table: "blood_types",
                type: "datetimeoffset",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "last_modified_at",
                table: "appointments",
                type: "datetimeoffset",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "last_modified_at",
                table: "appointment_types",
                type: "datetimeoffset",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.UpdateData(
                table: "persons",
                keyColumn: "id",
                keyValue: new Guid("00000000-0000-0000-0000-000000000000"),
                column: "last_modified_at",
                value: new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.UpdateData(
                table: "providers",
                keyColumn: "id",
                keyValue: "00000000-0000-0000-0000-000000000000@0",
                column: "last_modified_at",
                value: new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            BackfillLastModifiedAt(migrationBuilder);
        }

        private static void BackfillLastModifiedAt(MigrationBuilder migrationBuilder)
        {
            string[] tables =
            [
                "appointment_types",
                "appointments",
                "blood_types",
                "currencies",
                "genders",
                "locations",
                "patients",
                "payment_methods",
                "payment_statuses",
                "payment_types",
                "payments",
                "persons",
                "providers",
                "recalls",
                "service_statuses",
                "services",
                "titles"
            ];

            foreach (string table in tables)
            {
                migrationBuilder.Sql($"""
                    UPDATE {table}
                    SET last_modified_at = COALESCE(updated_at, deleted_at, created_at, last_synced_at);
                    """);
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "last_modified_at",
                table: "titles");

            migrationBuilder.DropColumn(
                name: "last_modified_at",
                table: "services");

            migrationBuilder.DropColumn(
                name: "last_modified_at",
                table: "service_statuses");

            migrationBuilder.DropColumn(
                name: "last_modified_at",
                table: "recalls");

            migrationBuilder.DropColumn(
                name: "last_modified_at",
                table: "providers");

            migrationBuilder.DropColumn(
                name: "last_modified_at",
                table: "persons");

            migrationBuilder.DropColumn(
                name: "last_modified_at",
                table: "payments");

            migrationBuilder.DropColumn(
                name: "last_modified_at",
                table: "payment_types");

            migrationBuilder.DropColumn(
                name: "last_modified_at",
                table: "payment_statuses");

            migrationBuilder.DropColumn(
                name: "last_modified_at",
                table: "payment_methods");

            migrationBuilder.DropColumn(
                name: "last_modified_at",
                table: "patients");

            migrationBuilder.DropColumn(
                name: "last_modified_at",
                table: "locations");

            migrationBuilder.DropColumn(
                name: "last_modified_at",
                table: "genders");

            migrationBuilder.DropColumn(
                name: "last_modified_at",
                table: "currencies");

            migrationBuilder.DropColumn(
                name: "last_modified_at",
                table: "blood_types");

            migrationBuilder.DropColumn(
                name: "last_modified_at",
                table: "appointments");

            migrationBuilder.DropColumn(
                name: "last_modified_at",
                table: "appointment_types");
        }
    }
}
