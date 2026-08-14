using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinic.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAuditFieldsForLookupTablesAndProviders : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "created_at",
                table: "service_statuses",
                type: "datetimeoffset",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<string>(
                name: "created_by_provider_id",
                table: "service_statuses",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: false,
                defaultValue: "00000000-0000-0000-0000-000000000000@0");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                table: "service_statuses",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "deleted_by_provider_id",
                table: "service_statuses",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "updated_at",
                table: "service_statuses",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "updated_by_provider_id",
                table: "service_statuses",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "created_at",
                table: "providers",
                type: "datetimeoffset",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<string>(
                name: "created_by_provider_id",
                table: "providers",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                table: "providers",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "deleted_by_provider_id",
                table: "providers",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "updated_at",
                table: "providers",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "updated_by_provider_id",
                table: "providers",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "created_at",
                table: "payment_types",
                type: "datetimeoffset",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<string>(
                name: "created_by_provider_id",
                table: "payment_types",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: false,
                defaultValue: "00000000-0000-0000-0000-000000000000@0");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                table: "payment_types",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "deleted_by_provider_id",
                table: "payment_types",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "updated_at",
                table: "payment_types",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "updated_by_provider_id",
                table: "payment_types",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "created_at",
                table: "payment_statuses",
                type: "datetimeoffset",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<string>(
                name: "created_by_provider_id",
                table: "payment_statuses",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: false,
                defaultValue: "00000000-0000-0000-0000-000000000000@0");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                table: "payment_statuses",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "deleted_by_provider_id",
                table: "payment_statuses",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "updated_at",
                table: "payment_statuses",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "updated_by_provider_id",
                table: "payment_statuses",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "created_at",
                table: "payment_methods",
                type: "datetimeoffset",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<string>(
                name: "created_by_provider_id",
                table: "payment_methods",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: false,
                defaultValue: "00000000-0000-0000-0000-000000000000@0");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                table: "payment_methods",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "deleted_by_provider_id",
                table: "payment_methods",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "updated_at",
                table: "payment_methods",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "updated_by_provider_id",
                table: "payment_methods",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "created_at",
                table: "locations",
                type: "datetimeoffset",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<string>(
                name: "created_by_provider_id",
                table: "locations",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: false,
                defaultValue: "00000000-0000-0000-0000-000000000000@0");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                table: "locations",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "deleted_by_provider_id",
                table: "locations",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "updated_at",
                table: "locations",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "updated_by_provider_id",
                table: "locations",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "created_at",
                table: "genders",
                type: "datetimeoffset",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<string>(
                name: "created_by_provider_id",
                table: "genders",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: false,
                defaultValue: "00000000-0000-0000-0000-000000000000@0");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                table: "genders",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "deleted_by_provider_id",
                table: "genders",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "updated_at",
                table: "genders",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "updated_by_provider_id",
                table: "genders",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "created_at",
                table: "currencies",
                type: "datetimeoffset",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<string>(
                name: "created_by_provider_id",
                table: "currencies",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: false,
                defaultValue: "00000000-0000-0000-0000-000000000000@0");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                table: "currencies",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "deleted_by_provider_id",
                table: "currencies",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "updated_at",
                table: "currencies",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "updated_by_provider_id",
                table: "currencies",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "created_at",
                table: "blood_types",
                type: "datetimeoffset",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<string>(
                name: "created_by_provider_id",
                table: "blood_types",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: false,
                defaultValue: "00000000-0000-0000-0000-000000000000@0");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                table: "blood_types",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "deleted_by_provider_id",
                table: "blood_types",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "updated_at",
                table: "blood_types",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "updated_by_provider_id",
                table: "blood_types",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "created_at",
                table: "appointment_types",
                type: "datetimeoffset",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<string>(
                name: "created_by_provider_id",
                table: "appointment_types",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: false,
                defaultValue: "00000000-0000-0000-0000-000000000000@0");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                table: "appointment_types",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "deleted_by_provider_id",
                table: "appointment_types",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "updated_at",
                table: "appointment_types",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "updated_by_provider_id",
                table: "appointment_types",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.InsertData(
                table: "persons",
                columns: new[] { "id", "address", "birth_date", "blood_type_id", "core_id", "country_code", "created_at", "created_by_provider_id", "customer_id", "deleted_at", "deleted_by_provider_id", "email_address", "father_name", "first_name", "gender_id", "is_active", "last_name", "phone_number", "profile_photo", "title_id", "updated_at", "updated_by_provider_id" },
                values: new object[] { new Guid("00000000-0000-0000-0000-000000000000"), null, null, null, "0", null, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, new Guid("00000000-0000-0000-0000-000000000000"), null, null, null, null, "Server", null, true, null, null, null, null, null, null });

            migrationBuilder.InsertData(
                table: "providers",
                columns: new[] { "id", "color", "core_id", "created_at", "created_by_provider_id", "customer_id", "deleted_at", "deleted_by_provider_id", "is_locked", "last_successful_login", "locked_until", "login_attempts", "password", "person_id", "updated_at", "updated_by_provider_id", "username", "working_hours_end", "working_hours_start" },
                values: new object[] { "00000000-0000-0000-0000-000000000000@0", null, "0", new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, new Guid("00000000-0000-0000-0000-000000000000"), null, null, false, null, null, 0, "server", new Guid("00000000-0000-0000-0000-000000000000"), null, null, "server", new TimeOnly(23, 59, 0), new TimeOnly(0, 0, 0) });

            migrationBuilder.CreateIndex(
                name: "IX_service_statuses_created_by_provider_id",
                table: "service_statuses",
                column: "created_by_provider_id");

            migrationBuilder.CreateIndex(
                name: "IX_service_statuses_deleted_by_provider_id",
                table: "service_statuses",
                column: "deleted_by_provider_id");

            migrationBuilder.CreateIndex(
                name: "IX_service_statuses_updated_by_provider_id",
                table: "service_statuses",
                column: "updated_by_provider_id");

            migrationBuilder.CreateIndex(
                name: "IX_providers_created_by_provider_id",
                table: "providers",
                column: "created_by_provider_id");

            migrationBuilder.CreateIndex(
                name: "IX_providers_deleted_by_provider_id",
                table: "providers",
                column: "deleted_by_provider_id");

            migrationBuilder.CreateIndex(
                name: "IX_providers_updated_by_provider_id",
                table: "providers",
                column: "updated_by_provider_id");

            migrationBuilder.CreateIndex(
                name: "IX_payment_types_created_by_provider_id",
                table: "payment_types",
                column: "created_by_provider_id");

            migrationBuilder.CreateIndex(
                name: "IX_payment_types_deleted_by_provider_id",
                table: "payment_types",
                column: "deleted_by_provider_id");

            migrationBuilder.CreateIndex(
                name: "IX_payment_types_updated_by_provider_id",
                table: "payment_types",
                column: "updated_by_provider_id");

            migrationBuilder.CreateIndex(
                name: "IX_payment_statuses_created_by_provider_id",
                table: "payment_statuses",
                column: "created_by_provider_id");

            migrationBuilder.CreateIndex(
                name: "IX_payment_statuses_deleted_by_provider_id",
                table: "payment_statuses",
                column: "deleted_by_provider_id");

            migrationBuilder.CreateIndex(
                name: "IX_payment_statuses_updated_by_provider_id",
                table: "payment_statuses",
                column: "updated_by_provider_id");

            migrationBuilder.CreateIndex(
                name: "IX_payment_methods_created_by_provider_id",
                table: "payment_methods",
                column: "created_by_provider_id");

            migrationBuilder.CreateIndex(
                name: "IX_payment_methods_deleted_by_provider_id",
                table: "payment_methods",
                column: "deleted_by_provider_id");

            migrationBuilder.CreateIndex(
                name: "IX_payment_methods_updated_by_provider_id",
                table: "payment_methods",
                column: "updated_by_provider_id");

            migrationBuilder.CreateIndex(
                name: "IX_locations_created_by_provider_id",
                table: "locations",
                column: "created_by_provider_id");

            migrationBuilder.CreateIndex(
                name: "IX_locations_deleted_by_provider_id",
                table: "locations",
                column: "deleted_by_provider_id");

            migrationBuilder.CreateIndex(
                name: "IX_locations_updated_by_provider_id",
                table: "locations",
                column: "updated_by_provider_id");

            migrationBuilder.CreateIndex(
                name: "IX_genders_created_by_provider_id",
                table: "genders",
                column: "created_by_provider_id");

            migrationBuilder.CreateIndex(
                name: "IX_genders_deleted_by_provider_id",
                table: "genders",
                column: "deleted_by_provider_id");

            migrationBuilder.CreateIndex(
                name: "IX_genders_updated_by_provider_id",
                table: "genders",
                column: "updated_by_provider_id");

            migrationBuilder.CreateIndex(
                name: "IX_currencies_created_by_provider_id",
                table: "currencies",
                column: "created_by_provider_id");

            migrationBuilder.CreateIndex(
                name: "IX_currencies_deleted_by_provider_id",
                table: "currencies",
                column: "deleted_by_provider_id");

            migrationBuilder.CreateIndex(
                name: "IX_currencies_updated_by_provider_id",
                table: "currencies",
                column: "updated_by_provider_id");

            migrationBuilder.CreateIndex(
                name: "IX_blood_types_created_by_provider_id",
                table: "blood_types",
                column: "created_by_provider_id");

            migrationBuilder.CreateIndex(
                name: "IX_blood_types_deleted_by_provider_id",
                table: "blood_types",
                column: "deleted_by_provider_id");

            migrationBuilder.CreateIndex(
                name: "IX_blood_types_updated_by_provider_id",
                table: "blood_types",
                column: "updated_by_provider_id");

            migrationBuilder.CreateIndex(
                name: "IX_appointment_types_created_by_provider_id",
                table: "appointment_types",
                column: "created_by_provider_id");

            migrationBuilder.CreateIndex(
                name: "IX_appointment_types_deleted_by_provider_id",
                table: "appointment_types",
                column: "deleted_by_provider_id");

            migrationBuilder.CreateIndex(
                name: "IX_appointment_types_updated_by_provider_id",
                table: "appointment_types",
                column: "updated_by_provider_id");

            migrationBuilder.AddForeignKey(
                name: "FK_appointment_types_created_by_provider",
                table: "appointment_types",
                column: "created_by_provider_id",
                principalTable: "providers",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_appointment_types_deleted_by_provider",
                table: "appointment_types",
                column: "deleted_by_provider_id",
                principalTable: "providers",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_appointment_types_updated_by_provider",
                table: "appointment_types",
                column: "updated_by_provider_id",
                principalTable: "providers",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_blood_types_created_by_provider",
                table: "blood_types",
                column: "created_by_provider_id",
                principalTable: "providers",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_blood_types_deleted_by_provider",
                table: "blood_types",
                column: "deleted_by_provider_id",
                principalTable: "providers",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_blood_types_updated_by_provider",
                table: "blood_types",
                column: "updated_by_provider_id",
                principalTable: "providers",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_currencies_created_by_provider",
                table: "currencies",
                column: "created_by_provider_id",
                principalTable: "providers",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_currencies_deleted_by_provider",
                table: "currencies",
                column: "deleted_by_provider_id",
                principalTable: "providers",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_currencies_updated_by_provider",
                table: "currencies",
                column: "updated_by_provider_id",
                principalTable: "providers",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_genders_created_by_provider",
                table: "genders",
                column: "created_by_provider_id",
                principalTable: "providers",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_genders_deleted_by_provider",
                table: "genders",
                column: "deleted_by_provider_id",
                principalTable: "providers",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_genders_updated_by_provider",
                table: "genders",
                column: "updated_by_provider_id",
                principalTable: "providers",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_locations_created_by_provider",
                table: "locations",
                column: "created_by_provider_id",
                principalTable: "providers",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_locations_deleted_by_provider",
                table: "locations",
                column: "deleted_by_provider_id",
                principalTable: "providers",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_locations_updated_by_provider",
                table: "locations",
                column: "updated_by_provider_id",
                principalTable: "providers",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_payment_methods_created_by_provider",
                table: "payment_methods",
                column: "created_by_provider_id",
                principalTable: "providers",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_payment_methods_deleted_by_provider",
                table: "payment_methods",
                column: "deleted_by_provider_id",
                principalTable: "providers",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_payment_methods_updated_by_provider",
                table: "payment_methods",
                column: "updated_by_provider_id",
                principalTable: "providers",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_payment_statuses_created_by_provider",
                table: "payment_statuses",
                column: "created_by_provider_id",
                principalTable: "providers",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_payment_statuses_deleted_by_provider",
                table: "payment_statuses",
                column: "deleted_by_provider_id",
                principalTable: "providers",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_payment_statuses_updated_by_provider",
                table: "payment_statuses",
                column: "updated_by_provider_id",
                principalTable: "providers",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_payment_types_created_by_provider",
                table: "payment_types",
                column: "created_by_provider_id",
                principalTable: "providers",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_payment_types_deleted_by_provider",
                table: "payment_types",
                column: "deleted_by_provider_id",
                principalTable: "providers",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_payment_types_updated_by_provider",
                table: "payment_types",
                column: "updated_by_provider_id",
                principalTable: "providers",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_providers_created_by_provider",
                table: "providers",
                column: "created_by_provider_id",
                principalTable: "providers",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_providers_deleted_by_provider",
                table: "providers",
                column: "deleted_by_provider_id",
                principalTable: "providers",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_providers_updated_by_provider",
                table: "providers",
                column: "updated_by_provider_id",
                principalTable: "providers",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_service_statuses_created_by_provider",
                table: "service_statuses",
                column: "created_by_provider_id",
                principalTable: "providers",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_service_statuses_deleted_by_provider",
                table: "service_statuses",
                column: "deleted_by_provider_id",
                principalTable: "providers",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_service_statuses_updated_by_provider",
                table: "service_statuses",
                column: "updated_by_provider_id",
                principalTable: "providers",
                principalColumn: "id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_appointment_types_created_by_provider",
                table: "appointment_types");

            migrationBuilder.DropForeignKey(
                name: "FK_appointment_types_deleted_by_provider",
                table: "appointment_types");

            migrationBuilder.DropForeignKey(
                name: "FK_appointment_types_updated_by_provider",
                table: "appointment_types");

            migrationBuilder.DropForeignKey(
                name: "FK_blood_types_created_by_provider",
                table: "blood_types");

            migrationBuilder.DropForeignKey(
                name: "FK_blood_types_deleted_by_provider",
                table: "blood_types");

            migrationBuilder.DropForeignKey(
                name: "FK_blood_types_updated_by_provider",
                table: "blood_types");

            migrationBuilder.DropForeignKey(
                name: "FK_currencies_created_by_provider",
                table: "currencies");

            migrationBuilder.DropForeignKey(
                name: "FK_currencies_deleted_by_provider",
                table: "currencies");

            migrationBuilder.DropForeignKey(
                name: "FK_currencies_updated_by_provider",
                table: "currencies");

            migrationBuilder.DropForeignKey(
                name: "FK_genders_created_by_provider",
                table: "genders");

            migrationBuilder.DropForeignKey(
                name: "FK_genders_deleted_by_provider",
                table: "genders");

            migrationBuilder.DropForeignKey(
                name: "FK_genders_updated_by_provider",
                table: "genders");

            migrationBuilder.DropForeignKey(
                name: "FK_locations_created_by_provider",
                table: "locations");

            migrationBuilder.DropForeignKey(
                name: "FK_locations_deleted_by_provider",
                table: "locations");

            migrationBuilder.DropForeignKey(
                name: "FK_locations_updated_by_provider",
                table: "locations");

            migrationBuilder.DropForeignKey(
                name: "FK_payment_methods_created_by_provider",
                table: "payment_methods");

            migrationBuilder.DropForeignKey(
                name: "FK_payment_methods_deleted_by_provider",
                table: "payment_methods");

            migrationBuilder.DropForeignKey(
                name: "FK_payment_methods_updated_by_provider",
                table: "payment_methods");

            migrationBuilder.DropForeignKey(
                name: "FK_payment_statuses_created_by_provider",
                table: "payment_statuses");

            migrationBuilder.DropForeignKey(
                name: "FK_payment_statuses_deleted_by_provider",
                table: "payment_statuses");

            migrationBuilder.DropForeignKey(
                name: "FK_payment_statuses_updated_by_provider",
                table: "payment_statuses");

            migrationBuilder.DropForeignKey(
                name: "FK_payment_types_created_by_provider",
                table: "payment_types");

            migrationBuilder.DropForeignKey(
                name: "FK_payment_types_deleted_by_provider",
                table: "payment_types");

            migrationBuilder.DropForeignKey(
                name: "FK_payment_types_updated_by_provider",
                table: "payment_types");

            migrationBuilder.DropForeignKey(
                name: "FK_providers_created_by_provider",
                table: "providers");

            migrationBuilder.DropForeignKey(
                name: "FK_providers_deleted_by_provider",
                table: "providers");

            migrationBuilder.DropForeignKey(
                name: "FK_providers_updated_by_provider",
                table: "providers");

            migrationBuilder.DropForeignKey(
                name: "FK_service_statuses_created_by_provider",
                table: "service_statuses");

            migrationBuilder.DropForeignKey(
                name: "FK_service_statuses_deleted_by_provider",
                table: "service_statuses");

            migrationBuilder.DropForeignKey(
                name: "FK_service_statuses_updated_by_provider",
                table: "service_statuses");

            migrationBuilder.DropIndex(
                name: "IX_service_statuses_created_by_provider_id",
                table: "service_statuses");

            migrationBuilder.DropIndex(
                name: "IX_service_statuses_deleted_by_provider_id",
                table: "service_statuses");

            migrationBuilder.DropIndex(
                name: "IX_service_statuses_updated_by_provider_id",
                table: "service_statuses");

            migrationBuilder.DropIndex(
                name: "IX_providers_created_by_provider_id",
                table: "providers");

            migrationBuilder.DropIndex(
                name: "IX_providers_deleted_by_provider_id",
                table: "providers");

            migrationBuilder.DropIndex(
                name: "IX_providers_updated_by_provider_id",
                table: "providers");

            migrationBuilder.DropIndex(
                name: "IX_payment_types_created_by_provider_id",
                table: "payment_types");

            migrationBuilder.DropIndex(
                name: "IX_payment_types_deleted_by_provider_id",
                table: "payment_types");

            migrationBuilder.DropIndex(
                name: "IX_payment_types_updated_by_provider_id",
                table: "payment_types");

            migrationBuilder.DropIndex(
                name: "IX_payment_statuses_created_by_provider_id",
                table: "payment_statuses");

            migrationBuilder.DropIndex(
                name: "IX_payment_statuses_deleted_by_provider_id",
                table: "payment_statuses");

            migrationBuilder.DropIndex(
                name: "IX_payment_statuses_updated_by_provider_id",
                table: "payment_statuses");

            migrationBuilder.DropIndex(
                name: "IX_payment_methods_created_by_provider_id",
                table: "payment_methods");

            migrationBuilder.DropIndex(
                name: "IX_payment_methods_deleted_by_provider_id",
                table: "payment_methods");

            migrationBuilder.DropIndex(
                name: "IX_payment_methods_updated_by_provider_id",
                table: "payment_methods");

            migrationBuilder.DropIndex(
                name: "IX_locations_created_by_provider_id",
                table: "locations");

            migrationBuilder.DropIndex(
                name: "IX_locations_deleted_by_provider_id",
                table: "locations");

            migrationBuilder.DropIndex(
                name: "IX_locations_updated_by_provider_id",
                table: "locations");

            migrationBuilder.DropIndex(
                name: "IX_genders_created_by_provider_id",
                table: "genders");

            migrationBuilder.DropIndex(
                name: "IX_genders_deleted_by_provider_id",
                table: "genders");

            migrationBuilder.DropIndex(
                name: "IX_genders_updated_by_provider_id",
                table: "genders");

            migrationBuilder.DropIndex(
                name: "IX_currencies_created_by_provider_id",
                table: "currencies");

            migrationBuilder.DropIndex(
                name: "IX_currencies_deleted_by_provider_id",
                table: "currencies");

            migrationBuilder.DropIndex(
                name: "IX_currencies_updated_by_provider_id",
                table: "currencies");

            migrationBuilder.DropIndex(
                name: "IX_blood_types_created_by_provider_id",
                table: "blood_types");

            migrationBuilder.DropIndex(
                name: "IX_blood_types_deleted_by_provider_id",
                table: "blood_types");

            migrationBuilder.DropIndex(
                name: "IX_blood_types_updated_by_provider_id",
                table: "blood_types");

            migrationBuilder.DropIndex(
                name: "IX_appointment_types_created_by_provider_id",
                table: "appointment_types");

            migrationBuilder.DropIndex(
                name: "IX_appointment_types_deleted_by_provider_id",
                table: "appointment_types");

            migrationBuilder.DropIndex(
                name: "IX_appointment_types_updated_by_provider_id",
                table: "appointment_types");

            migrationBuilder.DeleteData(
                table: "providers",
                keyColumn: "id",
                keyValue: "00000000-0000-0000-0000-000000000000@0");

            migrationBuilder.DeleteData(
                table: "persons",
                keyColumn: "id",
                keyValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.DropColumn(
                name: "created_at",
                table: "service_statuses");

            migrationBuilder.DropColumn(
                name: "created_by_provider_id",
                table: "service_statuses");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                table: "service_statuses");

            migrationBuilder.DropColumn(
                name: "deleted_by_provider_id",
                table: "service_statuses");

            migrationBuilder.DropColumn(
                name: "updated_at",
                table: "service_statuses");

            migrationBuilder.DropColumn(
                name: "updated_by_provider_id",
                table: "service_statuses");

            migrationBuilder.DropColumn(
                name: "created_at",
                table: "providers");

            migrationBuilder.DropColumn(
                name: "created_by_provider_id",
                table: "providers");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                table: "providers");

            migrationBuilder.DropColumn(
                name: "deleted_by_provider_id",
                table: "providers");

            migrationBuilder.DropColumn(
                name: "updated_at",
                table: "providers");

            migrationBuilder.DropColumn(
                name: "updated_by_provider_id",
                table: "providers");

            migrationBuilder.DropColumn(
                name: "created_at",
                table: "payment_types");

            migrationBuilder.DropColumn(
                name: "created_by_provider_id",
                table: "payment_types");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                table: "payment_types");

            migrationBuilder.DropColumn(
                name: "deleted_by_provider_id",
                table: "payment_types");

            migrationBuilder.DropColumn(
                name: "updated_at",
                table: "payment_types");

            migrationBuilder.DropColumn(
                name: "updated_by_provider_id",
                table: "payment_types");

            migrationBuilder.DropColumn(
                name: "created_at",
                table: "payment_statuses");

            migrationBuilder.DropColumn(
                name: "created_by_provider_id",
                table: "payment_statuses");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                table: "payment_statuses");

            migrationBuilder.DropColumn(
                name: "deleted_by_provider_id",
                table: "payment_statuses");

            migrationBuilder.DropColumn(
                name: "updated_at",
                table: "payment_statuses");

            migrationBuilder.DropColumn(
                name: "updated_by_provider_id",
                table: "payment_statuses");

            migrationBuilder.DropColumn(
                name: "created_at",
                table: "payment_methods");

            migrationBuilder.DropColumn(
                name: "created_by_provider_id",
                table: "payment_methods");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                table: "payment_methods");

            migrationBuilder.DropColumn(
                name: "deleted_by_provider_id",
                table: "payment_methods");

            migrationBuilder.DropColumn(
                name: "updated_at",
                table: "payment_methods");

            migrationBuilder.DropColumn(
                name: "updated_by_provider_id",
                table: "payment_methods");

            migrationBuilder.DropColumn(
                name: "created_at",
                table: "locations");

            migrationBuilder.DropColumn(
                name: "created_by_provider_id",
                table: "locations");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                table: "locations");

            migrationBuilder.DropColumn(
                name: "deleted_by_provider_id",
                table: "locations");

            migrationBuilder.DropColumn(
                name: "updated_at",
                table: "locations");

            migrationBuilder.DropColumn(
                name: "updated_by_provider_id",
                table: "locations");

            migrationBuilder.DropColumn(
                name: "created_at",
                table: "genders");

            migrationBuilder.DropColumn(
                name: "created_by_provider_id",
                table: "genders");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                table: "genders");

            migrationBuilder.DropColumn(
                name: "deleted_by_provider_id",
                table: "genders");

            migrationBuilder.DropColumn(
                name: "updated_at",
                table: "genders");

            migrationBuilder.DropColumn(
                name: "updated_by_provider_id",
                table: "genders");

            migrationBuilder.DropColumn(
                name: "created_at",
                table: "currencies");

            migrationBuilder.DropColumn(
                name: "created_by_provider_id",
                table: "currencies");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                table: "currencies");

            migrationBuilder.DropColumn(
                name: "deleted_by_provider_id",
                table: "currencies");

            migrationBuilder.DropColumn(
                name: "updated_at",
                table: "currencies");

            migrationBuilder.DropColumn(
                name: "updated_by_provider_id",
                table: "currencies");

            migrationBuilder.DropColumn(
                name: "created_at",
                table: "blood_types");

            migrationBuilder.DropColumn(
                name: "created_by_provider_id",
                table: "blood_types");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                table: "blood_types");

            migrationBuilder.DropColumn(
                name: "deleted_by_provider_id",
                table: "blood_types");

            migrationBuilder.DropColumn(
                name: "updated_at",
                table: "blood_types");

            migrationBuilder.DropColumn(
                name: "updated_by_provider_id",
                table: "blood_types");

            migrationBuilder.DropColumn(
                name: "created_at",
                table: "appointment_types");

            migrationBuilder.DropColumn(
                name: "created_by_provider_id",
                table: "appointment_types");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                table: "appointment_types");

            migrationBuilder.DropColumn(
                name: "deleted_by_provider_id",
                table: "appointment_types");

            migrationBuilder.DropColumn(
                name: "updated_at",
                table: "appointment_types");

            migrationBuilder.DropColumn(
                name: "updated_by_provider_id",
                table: "appointment_types");
        }
    }
}
