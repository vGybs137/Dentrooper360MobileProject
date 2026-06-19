using System;
using Microsoft.EntityFrameworkCore.Migrations;
#nullable disable

namespace Clinic.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class ReplaceLastSyncedAtWithSyncColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_payments_currencies_currency_id",
                table: "payments");

            migrationBuilder.DropForeignKey(
                name: "FK_payments_patients_patient_id",
                table: "payments");

            migrationBuilder.DropForeignKey(
                name: "FK_payments_payment_methods_method_id",
                table: "payments");

            migrationBuilder.DropForeignKey(
                name: "FK_payments_payment_types_type_id",
                table: "payments");

            migrationBuilder.DropForeignKey(
                name: "FK_payments_providers_provider_id",
                table: "payments");

            migrationBuilder.DropIndex(
                name: "IX_titles_customer_id_core_id",
                table: "titles");

            migrationBuilder.DropIndex(
                name: "IX_services_customer_id_core_id",
                table: "services");

            migrationBuilder.DropIndex(
                name: "IX_service_statuses_customer_id_core_id",
                table: "service_statuses");

            migrationBuilder.DropIndex(
                name: "IX_roles_customer_id_core_id",
                table: "roles");

            migrationBuilder.DropIndex(
                name: "IX_recalls_customer_id_core_id",
                table: "recalls");

            migrationBuilder.DropIndex(
                name: "IX_providers_customer_id_core_id",
                table: "providers");

            migrationBuilder.DropIndex(
                name: "IX_persons_customer_id_core_id",
                table: "persons");

            migrationBuilder.DropIndex(
                name: "IX_payments_customer_id_core_id",
                table: "payments");

            migrationBuilder.DropIndex(
                name: "IX_payment_types_customer_id_core_id",
                table: "payment_types");

            migrationBuilder.DropIndex(
                name: "IX_payment_methods_customer_id_core_id",
                table: "payment_methods");

            migrationBuilder.DropIndex(
                name: "IX_patients_customer_id_core_id",
                table: "patients");

            migrationBuilder.DropIndex(
                name: "IX_genders_customer_id_core_id",
                table: "genders");

            migrationBuilder.DropIndex(
                name: "IX_currencies_customer_id_core_id",
                table: "currencies");

            migrationBuilder.DropIndex(
                name: "IX_blood_types_customer_id_core_id",
                table: "blood_types");

            migrationBuilder.DropIndex(
                name: "IX_appointments_customer_id_core_id",
                table: "appointments");

            migrationBuilder.DropIndex(
                name: "IX_appointment_types_customer_id_core_id",
                table: "appointment_types");

            migrationBuilder.DropColumn(
                name: "last_synced_at",
                table: "services");

            migrationBuilder.DropColumn(
                name: "last_synced_at",
                table: "recalls");

            migrationBuilder.DropColumn(
                name: "LastSyncedAt",
                table: "persons");

            migrationBuilder.DropColumn(
                name: "last_synced_at",
                table: "payments");

            migrationBuilder.DropColumn(
                name: "last_synced_at",
                table: "appointments");

            migrationBuilder.DropColumn(
                name: "created_at",
                table: "appointment_types");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                table: "appointment_types");

            migrationBuilder.DropColumn(
                name: "last_synced_at",
                table: "appointment_types");

            migrationBuilder.DropColumn(
                name: "modified_at",
                table: "appointment_types");

            migrationBuilder.DropColumn(
                name: "provider_id",
                table: "appointment_types");

            migrationBuilder.RenameIndex(
                name: "IX_titles_customer_id",
                table: "titles",
                newName: "UX_titles_customer_id");

            migrationBuilder.RenameColumn(
                name: "color",
                table: "services",
                newName: "Color");

            migrationBuilder.RenameIndex(
                name: "IX_services_customer_id",
                table: "services",
                newName: "UX_services_customer_id");

            migrationBuilder.RenameIndex(
                name: "IX_service_statuses_customer_id",
                table: "service_statuses",
                newName: "UX_service_statuses_customer_id");

            migrationBuilder.RenameIndex(
                name: "IX_roles_customer_id",
                table: "roles",
                newName: "UX_roles_customer_id");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "refresh_tokens",
                newName: "id");

            migrationBuilder.RenameIndex(
                name: "IX_recalls_customer_id",
                table: "recalls",
                newName: "UX_recalls_customer_id");

            migrationBuilder.RenameIndex(
                name: "IX_providers_customer_id",
                table: "providers",
                newName: "UX_providers_customer_id");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "provider_login_security",
                newName: "id");

            migrationBuilder.RenameIndex(
                name: "IX_persons_customer_id",
                table: "persons",
                newName: "UX_persons_customer_id");

            migrationBuilder.RenameColumn(
                name: "type_id",
                table: "payments",
                newName: "TypeId");

            migrationBuilder.RenameColumn(
                name: "provider_id",
                table: "payments",
                newName: "ProviderId");

            migrationBuilder.RenameColumn(
                name: "patient_id",
                table: "payments",
                newName: "PatientId");

            migrationBuilder.RenameColumn(
                name: "method_id",
                table: "payments",
                newName: "MethodId");

            migrationBuilder.RenameColumn(
                name: "currency_id",
                table: "payments",
                newName: "CurrencyId");

            migrationBuilder.RenameIndex(
                name: "IX_payment_types_customer_id",
                table: "payment_types",
                newName: "UX_payment_types_customer_id");

            migrationBuilder.RenameIndex(
                name: "IX_payment_methods_customer_id",
                table: "payment_methods",
                newName: "UX_payment_methods_customer_id");

            migrationBuilder.RenameIndex(
                name: "IX_genders_customer_id",
                table: "genders",
                newName: "UX_genders_customer_id");

            migrationBuilder.RenameIndex(
                name: "IX_currencies_customer_id",
                table: "currencies",
                newName: "UX_currencies_customer_id");

            migrationBuilder.RenameIndex(
                name: "IX_blood_types_customer_id",
                table: "blood_types",
                newName: "UX_blood_types_customer_id");

            migrationBuilder.RenameIndex(
                name: "IX_appointments_customer_id",
                table: "appointments",
                newName: "UX_appointments_customer_id");

            migrationBuilder.RenameIndex(
                name: "IX_appointment_types_customer_id",
                table: "appointment_types",
                newName: "UX_appointment_types_customer_id");

            migrationBuilder.AlterColumn<string>(
                name: "core_id",
                table: "titles",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "server_changed_at",
                table: "titles",
                type: "datetimeoffset",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<string>(
                name: "sync_operation",
                table: "titles",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "version",
                table: "titles",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AlterColumn<string>(
                name: "core_id",
                table: "services",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "deleted_by_provider_id",
                table: "services",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "server_changed_at",
                table: "services",
                type: "datetimeoffset",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<string>(
                name: "sync_operation",
                table: "services",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "version",
                table: "services",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AlterColumn<string>(
                name: "core_id",
                table: "service_statuses",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "server_changed_at",
                table: "service_statuses",
                type: "datetimeoffset",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<string>(
                name: "sync_operation",
                table: "service_statuses",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "version",
                table: "service_statuses",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AlterColumn<string>(
                name: "core_id",
                table: "roles",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50,
                oldNullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "server_changed_at",
                table: "roles",
                type: "datetimeoffset",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<string>(
                name: "sync_operation",
                table: "roles",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "version",
                table: "roles",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AlterColumn<string>(
                name: "customer_id",
                table: "refresh_tokens",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)",
                oldDefaultValue: "");

            migrationBuilder.AlterColumn<string>(
                name: "core_id",
                table: "recalls",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "deleted_by_provider_id",
                table: "recalls",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "server_changed_at",
                table: "recalls",
                type: "datetimeoffset",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<string>(
                name: "sync_operation",
                table: "recalls",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "version",
                table: "recalls",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AlterColumn<string>(
                name: "core_id",
                table: "providers",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "created_at",
                table: "providers",
                type: "datetimeoffset",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<Guid>(
                name: "created_by_provider_id",
                table: "providers",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                table: "providers",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "deleted_by_provider_id",
                table: "providers",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "modified_at",
                table: "providers",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "modified_by_provider_id",
                table: "providers",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "server_changed_at",
                table: "providers",
                type: "datetimeoffset",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<string>(
                name: "sync_operation",
                table: "providers",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "version",
                table: "providers",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<string>(
                name: "core_id",
                table: "provider_locations",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "server_changed_at",
                table: "provider_locations",
                type: "datetimeoffset",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<string>(
                name: "sync_operation",
                table: "provider_locations",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "version",
                table: "provider_locations",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AlterColumn<int>(
                name: "version",
                table: "persons",
                type: "int",
                nullable: false,
                defaultValue: 1,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<string>(
                name: "core_id",
                table: "persons",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "deleted_by_provider_id",
                table: "persons",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "server_changed_at",
                table: "persons",
                type: "datetimeoffset",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<string>(
                name: "sync_operation",
                table: "persons",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AlterColumn<string>(
                name: "core_id",
                table: "payments",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "deleted_by_provider_id",
                table: "payments",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "server_changed_at",
                table: "payments",
                type: "datetimeoffset",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<string>(
                name: "sync_operation",
                table: "payments",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "version",
                table: "payments",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AlterColumn<string>(
                name: "core_id",
                table: "payment_types",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "server_changed_at",
                table: "payment_types",
                type: "datetimeoffset",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<string>(
                name: "sync_operation",
                table: "payment_types",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "version",
                table: "payment_types",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AlterColumn<string>(
                name: "core_id",
                table: "payment_methods",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "server_changed_at",
                table: "payment_methods",
                type: "datetimeoffset",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<string>(
                name: "sync_operation",
                table: "payment_methods",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "version",
                table: "payment_methods",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AlterColumn<string>(
                name: "core_id",
                table: "patients",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "created_at",
                table: "patients",
                type: "datetimeoffset",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<Guid>(
                name: "created_by_provider_id",
                table: "patients",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                table: "patients",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "deleted_by_provider_id",
                table: "patients",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "modified_at",
                table: "patients",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "modified_by_provider_id",
                table: "patients",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "server_changed_at",
                table: "patients",
                type: "datetimeoffset",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<string>(
                name: "sync_operation",
                table: "patients",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "version",
                table: "patients",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AlterColumn<string>(
                name: "operation",
                table: "mobile_sync_outbox",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<string>(
                name: "entity_core_id",
                table: "mobile_sync_outbox",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "core_id",
                table: "locations",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "server_changed_at",
                table: "locations",
                type: "datetimeoffset",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<string>(
                name: "sync_operation",
                table: "locations",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "version",
                table: "locations",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AlterColumn<string>(
                name: "core_id",
                table: "genders",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "server_changed_at",
                table: "genders",
                type: "datetimeoffset",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<string>(
                name: "sync_operation",
                table: "genders",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "version",
                table: "genders",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AlterColumn<string>(
                name: "core_id",
                table: "currencies",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "server_changed_at",
                table: "currencies",
                type: "datetimeoffset",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<string>(
                name: "sync_operation",
                table: "currencies",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "version",
                table: "currencies",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AlterColumn<string>(
                name: "core_id",
                table: "blood_types",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "server_changed_at",
                table: "blood_types",
                type: "datetimeoffset",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<string>(
                name: "sync_operation",
                table: "blood_types",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "version",
                table: "blood_types",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AlterColumn<int>(
                name: "version",
                table: "appointments",
                type: "int",
                nullable: false,
                defaultValue: 1,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<string>(
                name: "subject",
                table: "appointments",
                type: "nvarchar(250)",
                maxLength: 250,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(250)",
                oldMaxLength: 250,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "core_id",
                table: "appointments",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "deleted_by_provider_id",
                table: "appointments",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "server_changed_at",
                table: "appointments",
                type: "datetimeoffset",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<string>(
                name: "sync_operation",
                table: "appointments",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AlterColumn<int>(
                name: "version",
                table: "appointment_types",
                type: "int",
                nullable: false,
                defaultValue: 1,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<string>(
                name: "core_id",
                table: "appointment_types",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "server_changed_at",
                table: "appointment_types",
                type: "datetimeoffset",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<string>(
                name: "sync_operation",
                table: "appointment_types",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_titles_customer_server_changed_at",
                table: "titles",
                columns: new[] { "customer_id", "server_changed_at" });

            migrationBuilder.CreateIndex(
                name: "UX_titles_customer_core_id",
                table: "titles",
                columns: new[] { "customer_id", "core_id" },
                unique: true,
                filter: "[core_id] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_services_customer_server_changed_at",
                table: "services",
                columns: new[] { "customer_id", "server_changed_at" });

            migrationBuilder.CreateIndex(
                name: "UX_services_customer_core_id",
                table: "services",
                columns: new[] { "customer_id", "core_id" },
                unique: true,
                filter: "[core_id] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_service_statuses_customer_server_changed_at",
                table: "service_statuses",
                columns: new[] { "customer_id", "server_changed_at" });

            migrationBuilder.CreateIndex(
                name: "UX_service_statuses_customer_core_id",
                table: "service_statuses",
                columns: new[] { "customer_id", "core_id" },
                unique: true,
                filter: "[core_id] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_roles_customer_server_changed_at",
                table: "roles",
                columns: new[] { "customer_id", "server_changed_at" });

            migrationBuilder.CreateIndex(
                name: "UX_roles_customer_core_id",
                table: "roles",
                columns: new[] { "customer_id", "core_id" },
                unique: true,
                filter: "[core_id] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_recalls_customer_server_changed_at",
                table: "recalls",
                columns: new[] { "customer_id", "server_changed_at" });

            migrationBuilder.CreateIndex(
                name: "UX_recalls_customer_core_id",
                table: "recalls",
                columns: new[] { "customer_id", "core_id" },
                unique: true,
                filter: "[core_id] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_providers_customer_server_changed_at",
                table: "providers",
                columns: new[] { "customer_id", "server_changed_at" });

            migrationBuilder.CreateIndex(
                name: "UX_providers_customer_core_id",
                table: "providers",
                columns: new[] { "customer_id", "core_id" },
                unique: true,
                filter: "[core_id] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_provider_locations_customer_server_changed_at",
                table: "provider_locations",
                columns: new[] { "customer_id", "server_changed_at" });

            migrationBuilder.CreateIndex(
                name: "UX_provider_locations_customer_core_id",
                table: "provider_locations",
                columns: new[] { "customer_id", "core_id" },
                unique: true,
                filter: "[core_id] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_provider_locations_customer_id",
                table: "provider_locations",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "IX_persons_customer_server_changed_at",
                table: "persons",
                columns: new[] { "customer_id", "server_changed_at" });

            migrationBuilder.CreateIndex(
                name: "UX_persons_customer_core_id",
                table: "persons",
                columns: new[] { "customer_id", "core_id" },
                unique: true,
                filter: "[core_id] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_payments_customer_server_changed_at",
                table: "payments",
                columns: new[] { "customer_id", "server_changed_at" });

            migrationBuilder.CreateIndex(
                name: "UX_payments_customer_core_id",
                table: "payments",
                columns: new[] { "customer_id", "core_id" },
                unique: true,
                filter: "[core_id] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_payments_customer_id",
                table: "payments",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "IX_payment_types_customer_server_changed_at",
                table: "payment_types",
                columns: new[] { "customer_id", "server_changed_at" });

            migrationBuilder.CreateIndex(
                name: "UX_payment_types_customer_core_id",
                table: "payment_types",
                columns: new[] { "customer_id", "core_id" },
                unique: true,
                filter: "[core_id] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_payment_methods_customer_server_changed_at",
                table: "payment_methods",
                columns: new[] { "customer_id", "server_changed_at" });

            migrationBuilder.CreateIndex(
                name: "UX_payment_methods_customer_core_id",
                table: "payment_methods",
                columns: new[] { "customer_id", "core_id" },
                unique: true,
                filter: "[core_id] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_patients_customer_server_changed_at",
                table: "patients",
                columns: new[] { "customer_id", "server_changed_at" });

            migrationBuilder.CreateIndex(
                name: "UX_patients_customer_core_id",
                table: "patients",
                columns: new[] { "customer_id", "core_id" },
                unique: true,
                filter: "[core_id] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_patients_customer_id",
                table: "patients",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "IX_locations_customer_server_changed_at",
                table: "locations",
                columns: new[] { "customer_id", "server_changed_at" });

            migrationBuilder.CreateIndex(
                name: "UX_locations_customer_core_id",
                table: "locations",
                columns: new[] { "customer_id", "core_id" },
                unique: true,
                filter: "[core_id] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_locations_customer_id",
                table: "locations",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "IX_genders_customer_server_changed_at",
                table: "genders",
                columns: new[] { "customer_id", "server_changed_at" });

            migrationBuilder.CreateIndex(
                name: "UX_genders_customer_core_id",
                table: "genders",
                columns: new[] { "customer_id", "core_id" },
                unique: true,
                filter: "[core_id] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_currencies_customer_server_changed_at",
                table: "currencies",
                columns: new[] { "customer_id", "server_changed_at" });

            migrationBuilder.CreateIndex(
                name: "UX_currencies_customer_core_id",
                table: "currencies",
                columns: new[] { "customer_id", "core_id" },
                unique: true,
                filter: "[core_id] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_blood_types_customer_server_changed_at",
                table: "blood_types",
                columns: new[] { "customer_id", "server_changed_at" });

            migrationBuilder.CreateIndex(
                name: "UX_blood_types_customer_core_id",
                table: "blood_types",
                columns: new[] { "customer_id", "core_id" },
                unique: true,
                filter: "[core_id] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_appointments_customer_server_changed_at",
                table: "appointments",
                columns: new[] { "customer_id", "server_changed_at" });

            migrationBuilder.CreateIndex(
                name: "UX_appointments_customer_core_id",
                table: "appointments",
                columns: new[] { "customer_id", "core_id" },
                unique: true,
                filter: "[core_id] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_appointment_types_customer_server_changed_at",
                table: "appointment_types",
                columns: new[] { "customer_id", "server_changed_at" });

            migrationBuilder.CreateIndex(
                name: "UX_appointment_types_customer_core_id",
                table: "appointment_types",
                columns: new[] { "customer_id", "core_id" },
                unique: true,
                filter: "[core_id] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_payments_currencies_CurrencyId",
                table: "payments",
                column: "CurrencyId",
                principalTable: "currencies",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_payments_patients_PatientId",
                table: "payments",
                column: "PatientId",
                principalTable: "patients",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_payments_payment_methods_MethodId",
                table: "payments",
                column: "MethodId",
                principalTable: "payment_methods",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_payments_payment_types_TypeId",
                table: "payments",
                column: "TypeId",
                principalTable: "payment_types",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_payments_providers_ProviderId",
                table: "payments",
                column: "ProviderId",
                principalTable: "providers",
                principalColumn: "id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_payments_currencies_CurrencyId",
                table: "payments");

            migrationBuilder.DropForeignKey(
                name: "FK_payments_patients_PatientId",
                table: "payments");

            migrationBuilder.DropForeignKey(
                name: "FK_payments_payment_methods_MethodId",
                table: "payments");

            migrationBuilder.DropForeignKey(
                name: "FK_payments_payment_types_TypeId",
                table: "payments");

            migrationBuilder.DropForeignKey(
                name: "FK_payments_providers_ProviderId",
                table: "payments");

            migrationBuilder.DropIndex(
                name: "IX_titles_customer_server_changed_at",
                table: "titles");

            migrationBuilder.DropIndex(
                name: "UX_titles_customer_core_id",
                table: "titles");

            migrationBuilder.DropIndex(
                name: "IX_services_customer_server_changed_at",
                table: "services");

            migrationBuilder.DropIndex(
                name: "UX_services_customer_core_id",
                table: "services");

            migrationBuilder.DropIndex(
                name: "IX_service_statuses_customer_server_changed_at",
                table: "service_statuses");

            migrationBuilder.DropIndex(
                name: "UX_service_statuses_customer_core_id",
                table: "service_statuses");

            migrationBuilder.DropIndex(
                name: "IX_roles_customer_server_changed_at",
                table: "roles");

            migrationBuilder.DropIndex(
                name: "UX_roles_customer_core_id",
                table: "roles");

            migrationBuilder.DropIndex(
                name: "IX_recalls_customer_server_changed_at",
                table: "recalls");

            migrationBuilder.DropIndex(
                name: "UX_recalls_customer_core_id",
                table: "recalls");

            migrationBuilder.DropIndex(
                name: "IX_providers_customer_server_changed_at",
                table: "providers");

            migrationBuilder.DropIndex(
                name: "UX_providers_customer_core_id",
                table: "providers");

            migrationBuilder.DropIndex(
                name: "IX_provider_locations_customer_server_changed_at",
                table: "provider_locations");

            migrationBuilder.DropIndex(
                name: "UX_provider_locations_customer_core_id",
                table: "provider_locations");

            migrationBuilder.DropIndex(
                name: "UX_provider_locations_customer_id",
                table: "provider_locations");

            migrationBuilder.DropIndex(
                name: "IX_persons_customer_server_changed_at",
                table: "persons");

            migrationBuilder.DropIndex(
                name: "UX_persons_customer_core_id",
                table: "persons");

            migrationBuilder.DropIndex(
                name: "IX_payments_customer_server_changed_at",
                table: "payments");

            migrationBuilder.DropIndex(
                name: "UX_payments_customer_core_id",
                table: "payments");

            migrationBuilder.DropIndex(
                name: "UX_payments_customer_id",
                table: "payments");

            migrationBuilder.DropIndex(
                name: "IX_payment_types_customer_server_changed_at",
                table: "payment_types");

            migrationBuilder.DropIndex(
                name: "UX_payment_types_customer_core_id",
                table: "payment_types");

            migrationBuilder.DropIndex(
                name: "IX_payment_methods_customer_server_changed_at",
                table: "payment_methods");

            migrationBuilder.DropIndex(
                name: "UX_payment_methods_customer_core_id",
                table: "payment_methods");

            migrationBuilder.DropIndex(
                name: "IX_patients_customer_server_changed_at",
                table: "patients");

            migrationBuilder.DropIndex(
                name: "UX_patients_customer_core_id",
                table: "patients");

            migrationBuilder.DropIndex(
                name: "UX_patients_customer_id",
                table: "patients");

            migrationBuilder.DropIndex(
                name: "IX_locations_customer_server_changed_at",
                table: "locations");

            migrationBuilder.DropIndex(
                name: "UX_locations_customer_core_id",
                table: "locations");

            migrationBuilder.DropIndex(
                name: "UX_locations_customer_id",
                table: "locations");

            migrationBuilder.DropIndex(
                name: "IX_genders_customer_server_changed_at",
                table: "genders");

            migrationBuilder.DropIndex(
                name: "UX_genders_customer_core_id",
                table: "genders");

            migrationBuilder.DropIndex(
                name: "IX_currencies_customer_server_changed_at",
                table: "currencies");

            migrationBuilder.DropIndex(
                name: "UX_currencies_customer_core_id",
                table: "currencies");

            migrationBuilder.DropIndex(
                name: "IX_blood_types_customer_server_changed_at",
                table: "blood_types");

            migrationBuilder.DropIndex(
                name: "UX_blood_types_customer_core_id",
                table: "blood_types");

            migrationBuilder.DropIndex(
                name: "IX_appointments_customer_server_changed_at",
                table: "appointments");

            migrationBuilder.DropIndex(
                name: "UX_appointments_customer_core_id",
                table: "appointments");

            migrationBuilder.DropIndex(
                name: "IX_appointment_types_customer_server_changed_at",
                table: "appointment_types");

            migrationBuilder.DropIndex(
                name: "UX_appointment_types_customer_core_id",
                table: "appointment_types");

            migrationBuilder.DropColumn(
                name: "server_changed_at",
                table: "titles");

            migrationBuilder.DropColumn(
                name: "sync_operation",
                table: "titles");

            migrationBuilder.DropColumn(
                name: "version",
                table: "titles");

            migrationBuilder.DropColumn(
                name: "deleted_by_provider_id",
                table: "services");

            migrationBuilder.DropColumn(
                name: "server_changed_at",
                table: "services");

            migrationBuilder.DropColumn(
                name: "sync_operation",
                table: "services");

            migrationBuilder.DropColumn(
                name: "version",
                table: "services");

            migrationBuilder.DropColumn(
                name: "server_changed_at",
                table: "service_statuses");

            migrationBuilder.DropColumn(
                name: "sync_operation",
                table: "service_statuses");

            migrationBuilder.DropColumn(
                name: "version",
                table: "service_statuses");

            migrationBuilder.DropColumn(
                name: "server_changed_at",
                table: "roles");

            migrationBuilder.DropColumn(
                name: "sync_operation",
                table: "roles");

            migrationBuilder.DropColumn(
                name: "version",
                table: "roles");

            migrationBuilder.DropColumn(
                name: "deleted_by_provider_id",
                table: "recalls");

            migrationBuilder.DropColumn(
                name: "server_changed_at",
                table: "recalls");

            migrationBuilder.DropColumn(
                name: "sync_operation",
                table: "recalls");

            migrationBuilder.DropColumn(
                name: "version",
                table: "recalls");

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
                name: "modified_at",
                table: "providers");

            migrationBuilder.DropColumn(
                name: "modified_by_provider_id",
                table: "providers");

            migrationBuilder.DropColumn(
                name: "server_changed_at",
                table: "providers");

            migrationBuilder.DropColumn(
                name: "sync_operation",
                table: "providers");

            migrationBuilder.DropColumn(
                name: "version",
                table: "providers");

            migrationBuilder.DropColumn(
                name: "core_id",
                table: "provider_locations");

            migrationBuilder.DropColumn(
                name: "server_changed_at",
                table: "provider_locations");

            migrationBuilder.DropColumn(
                name: "sync_operation",
                table: "provider_locations");

            migrationBuilder.DropColumn(
                name: "version",
                table: "provider_locations");

            migrationBuilder.DropColumn(
                name: "deleted_by_provider_id",
                table: "persons");

            migrationBuilder.DropColumn(
                name: "server_changed_at",
                table: "persons");

            migrationBuilder.DropColumn(
                name: "sync_operation",
                table: "persons");

            migrationBuilder.DropColumn(
                name: "deleted_by_provider_id",
                table: "payments");

            migrationBuilder.DropColumn(
                name: "server_changed_at",
                table: "payments");

            migrationBuilder.DropColumn(
                name: "sync_operation",
                table: "payments");

            migrationBuilder.DropColumn(
                name: "version",
                table: "payments");

            migrationBuilder.DropColumn(
                name: "server_changed_at",
                table: "payment_types");

            migrationBuilder.DropColumn(
                name: "sync_operation",
                table: "payment_types");

            migrationBuilder.DropColumn(
                name: "version",
                table: "payment_types");

            migrationBuilder.DropColumn(
                name: "server_changed_at",
                table: "payment_methods");

            migrationBuilder.DropColumn(
                name: "sync_operation",
                table: "payment_methods");

            migrationBuilder.DropColumn(
                name: "version",
                table: "payment_methods");

            migrationBuilder.DropColumn(
                name: "created_at",
                table: "patients");

            migrationBuilder.DropColumn(
                name: "created_by_provider_id",
                table: "patients");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                table: "patients");

            migrationBuilder.DropColumn(
                name: "deleted_by_provider_id",
                table: "patients");

            migrationBuilder.DropColumn(
                name: "modified_at",
                table: "patients");

            migrationBuilder.DropColumn(
                name: "modified_by_provider_id",
                table: "patients");

            migrationBuilder.DropColumn(
                name: "server_changed_at",
                table: "patients");

            migrationBuilder.DropColumn(
                name: "sync_operation",
                table: "patients");

            migrationBuilder.DropColumn(
                name: "version",
                table: "patients");

            migrationBuilder.DropColumn(
                name: "core_id",
                table: "locations");

            migrationBuilder.DropColumn(
                name: "server_changed_at",
                table: "locations");

            migrationBuilder.DropColumn(
                name: "sync_operation",
                table: "locations");

            migrationBuilder.DropColumn(
                name: "version",
                table: "locations");

            migrationBuilder.DropColumn(
                name: "server_changed_at",
                table: "genders");

            migrationBuilder.DropColumn(
                name: "sync_operation",
                table: "genders");

            migrationBuilder.DropColumn(
                name: "version",
                table: "genders");

            migrationBuilder.DropColumn(
                name: "server_changed_at",
                table: "currencies");

            migrationBuilder.DropColumn(
                name: "sync_operation",
                table: "currencies");

            migrationBuilder.DropColumn(
                name: "version",
                table: "currencies");

            migrationBuilder.DropColumn(
                name: "server_changed_at",
                table: "blood_types");

            migrationBuilder.DropColumn(
                name: "sync_operation",
                table: "blood_types");

            migrationBuilder.DropColumn(
                name: "version",
                table: "blood_types");

            migrationBuilder.DropColumn(
                name: "deleted_by_provider_id",
                table: "appointments");

            migrationBuilder.DropColumn(
                name: "server_changed_at",
                table: "appointments");

            migrationBuilder.DropColumn(
                name: "sync_operation",
                table: "appointments");

            migrationBuilder.DropColumn(
                name: "server_changed_at",
                table: "appointment_types");

            migrationBuilder.DropColumn(
                name: "sync_operation",
                table: "appointment_types");

            migrationBuilder.RenameIndex(
                name: "UX_titles_customer_id",
                table: "titles",
                newName: "IX_titles_customer_id");

            migrationBuilder.RenameColumn(
                name: "Color",
                table: "services",
                newName: "color");

            migrationBuilder.RenameIndex(
                name: "UX_services_customer_id",
                table: "services",
                newName: "IX_services_customer_id");

            migrationBuilder.RenameIndex(
                name: "UX_service_statuses_customer_id",
                table: "service_statuses",
                newName: "IX_service_statuses_customer_id");

            migrationBuilder.RenameIndex(
                name: "UX_roles_customer_id",
                table: "roles",
                newName: "IX_roles_customer_id");

            migrationBuilder.RenameColumn(
                name: "id",
                table: "refresh_tokens",
                newName: "Id");

            migrationBuilder.RenameIndex(
                name: "UX_recalls_customer_id",
                table: "recalls",
                newName: "IX_recalls_customer_id");

            migrationBuilder.RenameIndex(
                name: "UX_providers_customer_id",
                table: "providers",
                newName: "IX_providers_customer_id");

            migrationBuilder.RenameColumn(
                name: "id",
                table: "provider_login_security",
                newName: "Id");

            migrationBuilder.RenameIndex(
                name: "UX_persons_customer_id",
                table: "persons",
                newName: "IX_persons_customer_id");

            migrationBuilder.RenameColumn(
                name: "TypeId",
                table: "payments",
                newName: "type_id");

            migrationBuilder.RenameColumn(
                name: "ProviderId",
                table: "payments",
                newName: "provider_id");

            migrationBuilder.RenameColumn(
                name: "PatientId",
                table: "payments",
                newName: "patient_id");

            migrationBuilder.RenameColumn(
                name: "MethodId",
                table: "payments",
                newName: "method_id");

            migrationBuilder.RenameColumn(
                name: "CurrencyId",
                table: "payments",
                newName: "currency_id");

            migrationBuilder.RenameIndex(
                name: "UX_payment_types_customer_id",
                table: "payment_types",
                newName: "IX_payment_types_customer_id");

            migrationBuilder.RenameIndex(
                name: "UX_payment_methods_customer_id",
                table: "payment_methods",
                newName: "IX_payment_methods_customer_id");

            migrationBuilder.RenameIndex(
                name: "UX_genders_customer_id",
                table: "genders",
                newName: "IX_genders_customer_id");

            migrationBuilder.RenameIndex(
                name: "UX_currencies_customer_id",
                table: "currencies",
                newName: "IX_currencies_customer_id");

            migrationBuilder.RenameIndex(
                name: "UX_blood_types_customer_id",
                table: "blood_types",
                newName: "IX_blood_types_customer_id");

            migrationBuilder.RenameIndex(
                name: "UX_appointments_customer_id",
                table: "appointments",
                newName: "IX_appointments_customer_id");

            migrationBuilder.RenameIndex(
                name: "UX_appointment_types_customer_id",
                table: "appointment_types",
                newName: "IX_appointment_types_customer_id");

            migrationBuilder.AlterColumn<int>(
                name: "core_id",
                table: "titles",
                type: "int",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200,
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "core_id",
                table: "services",
                type: "int",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200,
                oldNullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "last_synced_at",
                table: "services",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "core_id",
                table: "service_statuses",
                type: "int",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "core_id",
                table: "roles",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "customer_id",
                table: "refresh_tokens",
                type: "nvarchar(450)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200);

            migrationBuilder.AlterColumn<int>(
                name: "core_id",
                table: "recalls",
                type: "int",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200,
                oldNullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "last_synced_at",
                table: "recalls",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "core_id",
                table: "providers",
                type: "int",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200,
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "version",
                table: "persons",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldDefaultValue: 1);

            migrationBuilder.AlterColumn<int>(
                name: "core_id",
                table: "persons",
                type: "int",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200,
                oldNullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "LastSyncedAt",
                table: "persons",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "core_id",
                table: "payments",
                type: "int",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200,
                oldNullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "last_synced_at",
                table: "payments",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "core_id",
                table: "payment_types",
                type: "int",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200,
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "core_id",
                table: "payment_methods",
                type: "int",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200,
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "core_id",
                table: "patients",
                type: "int",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200,
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "operation",
                table: "mobile_sync_outbox",
                type: "int",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20);

            migrationBuilder.AlterColumn<int>(
                name: "entity_core_id",
                table: "mobile_sync_outbox",
                type: "int",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200,
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "core_id",
                table: "genders",
                type: "int",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200,
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "core_id",
                table: "currencies",
                type: "int",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200,
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "core_id",
                table: "blood_types",
                type: "int",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200,
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "version",
                table: "appointments",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldDefaultValue: 1);

            migrationBuilder.AlterColumn<string>(
                name: "subject",
                table: "appointments",
                type: "nvarchar(250)",
                maxLength: 250,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(250)",
                oldMaxLength: 250);

            migrationBuilder.AlterColumn<int>(
                name: "core_id",
                table: "appointments",
                type: "int",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200,
                oldNullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "last_synced_at",
                table: "appointments",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "version",
                table: "appointment_types",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldDefaultValue: 1);

            migrationBuilder.AlterColumn<int>(
                name: "core_id",
                table: "appointment_types",
                type: "int",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200,
                oldNullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "created_at",
                table: "appointment_types",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                table: "appointment_types",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "last_synced_at",
                table: "appointment_types",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "modified_at",
                table: "appointment_types",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "provider_id",
                table: "appointment_types",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateIndex(
                name: "IX_titles_customer_id_core_id",
                table: "titles",
                columns: new[] { "customer_id", "core_id" },
                unique: true,
                filter: "([core_id] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_services_customer_id_core_id",
                table: "services",
                columns: new[] { "customer_id", "core_id" },
                unique: true,
                filter: "([core_id] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_service_statuses_customer_id_core_id",
                table: "service_statuses",
                columns: new[] { "customer_id", "core_id" },
                unique: true,
                filter: "([core_id] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_roles_customer_id_core_id",
                table: "roles",
                columns: new[] { "customer_id", "core_id" },
                unique: true,
                filter: "([core_id] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_recalls_customer_id_core_id",
                table: "recalls",
                columns: new[] { "customer_id", "core_id" },
                unique: true,
                filter: "([core_id] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_providers_customer_id_core_id",
                table: "providers",
                columns: new[] { "customer_id", "core_id" },
                unique: true,
                filter: "([core_id] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_persons_customer_id_core_id",
                table: "persons",
                columns: new[] { "customer_id", "core_id" },
                unique: true,
                filter: "([core_id] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_payments_customer_id_core_id",
                table: "payments",
                columns: new[] { "customer_id", "core_id" },
                unique: true,
                filter: "([core_id] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_payment_types_customer_id_core_id",
                table: "payment_types",
                columns: new[] { "customer_id", "core_id" },
                unique: true,
                filter: "([core_id] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_payment_methods_customer_id_core_id",
                table: "payment_methods",
                columns: new[] { "customer_id", "core_id" },
                unique: true,
                filter: "([core_id] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_patients_customer_id_core_id",
                table: "patients",
                columns: new[] { "customer_id", "core_id" },
                unique: true,
                filter: "([core_id] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_genders_customer_id_core_id",
                table: "genders",
                columns: new[] { "customer_id", "core_id" },
                unique: true,
                filter: "([core_id] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_currencies_customer_id_core_id",
                table: "currencies",
                columns: new[] { "customer_id", "core_id" },
                unique: true,
                filter: "([core_id] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_blood_types_customer_id_core_id",
                table: "blood_types",
                columns: new[] { "customer_id", "core_id" },
                unique: true,
                filter: "([core_id] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_appointments_customer_id_core_id",
                table: "appointments",
                columns: new[] { "customer_id", "core_id" },
                unique: true,
                filter: "([core_id] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_appointment_types_customer_id_core_id",
                table: "appointment_types",
                columns: new[] { "customer_id", "core_id" },
                unique: true,
                filter: "([core_id] IS NOT NULL)");

            migrationBuilder.AddForeignKey(
                name: "FK_payments_currencies_currency_id",
                table: "payments",
                column: "currency_id",
                principalTable: "currencies",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_payments_patients_patient_id",
                table: "payments",
                column: "patient_id",
                principalTable: "patients",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_payments_payment_methods_method_id",
                table: "payments",
                column: "method_id",
                principalTable: "payment_methods",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_payments_payment_types_type_id",
                table: "payments",
                column: "type_id",
                principalTable: "payment_types",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_payments_providers_provider_id",
                table: "payments",
                column: "provider_id",
                principalTable: "providers",
                principalColumn: "id");
        }
    }
}
