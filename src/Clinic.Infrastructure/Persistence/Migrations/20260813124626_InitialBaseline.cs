using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinic.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialBaseline : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "appointment_types",
                columns: table => new
                {
                    id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    core_id = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    customer_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    name_en = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    name_ar = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    name_fr = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    color = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_appointment_types", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "blood_types",
                columns: table => new
                {
                    id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    core_id = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    customer_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    name = table.Column<string>(type: "nvarchar(6)", maxLength: 6, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_blood_types", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "currencies",
                columns: table => new
                {
                    id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    core_id = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    customer_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    symbol = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    decimals = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_currencies", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "genders",
                columns: table => new
                {
                    id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    core_id = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    customer_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    name_en = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    name_ar = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    name_fr = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_genders", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "locations",
                columns: table => new
                {
                    id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    core_id = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    customer_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    name_en = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    name_ar = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    name_fr = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_locations", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "payment_methods",
                columns: table => new
                {
                    id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    core_id = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    customer_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    name_en = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    name_ar = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    name_fr = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_payment_methods", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "payment_statuses",
                columns: table => new
                {
                    id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    customer_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    core_id = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    name_en = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    name_ar = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    name_fr = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_payment_statuses", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "payment_types",
                columns: table => new
                {
                    id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    core_id = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    customer_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    name_en = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    name_ar = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    name_fr = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_payment_types", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "service_statuses",
                columns: table => new
                {
                    id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    core_id = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    customer_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    name_en = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    name_ar = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    name_fr = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    color = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_service_statuses", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "titles",
                columns: table => new
                {
                    id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    core_id = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    customer_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    name_en = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    name_ar = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    name_fr = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_titles", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "appointments",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    core_id = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    customer_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    provider_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    patient_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    type_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    location_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    subject = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    status = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: false, defaultValue: "New"),
                    description = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    start_time = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    end_time = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by_provider_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    updated_by_provider_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    deleted_by_provider_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_appointments", x => x.id);
                    table.ForeignKey(
                        name: "FK_appointments_location",
                        column: x => x.location_id,
                        principalTable: "locations",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_appointments_type",
                        column: x => x.type_id,
                        principalTable: "appointment_types",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "patients",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    core_id = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    customer_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    person_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    currency_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    is_vip = table.Column<bool>(type: "bit", nullable: false),
                    vip_status_date = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    balance = table.Column<int>(type: "int", nullable: false),
                    created_by_provider_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    updated_by_provider_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    deleted_by_provider_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_patients", x => x.id);
                    table.ForeignKey(
                        name: "FK_patients_currency",
                        column: x => x.currency_id,
                        principalTable: "currencies",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "payments",
                columns: table => new
                {
                    id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    customer_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    core_id = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    provider_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    patient_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    type_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    method_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    currency_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    status_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    amount = table.Column<int>(type: "int", nullable: false),
                    date = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    posted_date = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    is_posted = table.Column<bool>(type: "bit", nullable: false),
                    is_active = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                        .Annotation("Relational:DefaultConstraintName", "DF_payments_is_active"),
                    created_by_provider_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    updated_by_provider_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    deleted_by_provider_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_payments", x => x.id);
                    table.ForeignKey(
                        name: "FK_payments_currency",
                        column: x => x.currency_id,
                        principalTable: "currencies",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_payments_method",
                        column: x => x.method_id,
                        principalTable: "payment_methods",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_payments_patient",
                        column: x => x.patient_id,
                        principalTable: "patients",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_payments_status",
                        column: x => x.status_id,
                        principalTable: "payment_statuses",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_payments_type",
                        column: x => x.type_id,
                        principalTable: "payment_types",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "persons",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    core_id = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    customer_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    gender_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    blood_type_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    title_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    first_name = table.Column<string>(type: "nvarchar(75)", maxLength: 75, nullable: true),
                    father_name = table.Column<string>(type: "nvarchar(75)", maxLength: 75, nullable: true),
                    last_name = table.Column<string>(type: "nvarchar(75)", maxLength: 75, nullable: true),
                    birth_date = table.Column<DateOnly>(type: "date", nullable: true),
                    address = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    country_code = table.Column<string>(type: "varchar(5)", unicode: false, maxLength: 5, nullable: true),
                    phone_number = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: true),
                    email_address = table.Column<string>(type: "varchar(150)", unicode: false, maxLength: 150, nullable: true),
                    is_active = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                        .Annotation("Relational:DefaultConstraintName", "DF_persons_is_active"),
                    profile_photo = table.Column<byte[]>(type: "varbinary(max)", nullable: true),
                    created_by_provider_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    updated_by_provider_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    deleted_by_provider_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_persons", x => x.id);
                    table.ForeignKey(
                        name: "FK_persons_blood_type",
                        column: x => x.blood_type_id,
                        principalTable: "blood_types",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_persons_gender",
                        column: x => x.gender_id,
                        principalTable: "genders",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_persons_title",
                        column: x => x.title_id,
                        principalTable: "titles",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "providers",
                columns: table => new
                {
                    id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    core_id = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    customer_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    person_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    username = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false),
                    password = table.Column<string>(type: "varchar(max)", unicode: false, nullable: false),
                    color = table.Column<int>(type: "int", nullable: true),
                    working_hours_start = table.Column<TimeOnly>(type: "time", nullable: false),
                    working_hours_end = table.Column<TimeOnly>(type: "time", nullable: false),
                    last_successful_login = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    login_attempts = table.Column<int>(type: "int", nullable: false),
                    is_locked = table.Column<bool>(type: "bit", nullable: false),
                    locked_until = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_providers", x => x.id);
                    table.ForeignKey(
                        name: "FK_providers_person",
                        column: x => x.person_id,
                        principalTable: "persons",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "recalls",
                columns: table => new
                {
                    id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    customer_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    core_id = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    provider_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    patient_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    service_code = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: true),
                    service_name_en = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    service_name_ar = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    service_name_fr = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    interval = table.Column<int>(type: "int", nullable: false),
                    reminder_interval = table.Column<int>(type: "int", nullable: false),
                    date = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    due_date = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    note = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    is_active = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                        .Annotation("Relational:DefaultConstraintName", "DF_recalls_is_active"),
                    created_by_provider_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    updated_by_provider_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    deleted_by_provider_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_recalls", x => x.id);
                    table.ForeignKey(
                        name: "FK_recalls_created_by_provider",
                        column: x => x.created_by_provider_id,
                        principalTable: "providers",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_recalls_deleted_by_provider",
                        column: x => x.deleted_by_provider_id,
                        principalTable: "providers",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_recalls_patient",
                        column: x => x.patient_id,
                        principalTable: "patients",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_recalls_provider",
                        column: x => x.provider_id,
                        principalTable: "providers",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_recalls_updated_by_provider",
                        column: x => x.updated_by_provider_id,
                        principalTable: "providers",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "services",
                columns: table => new
                {
                    id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    customer_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    core_id = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    provider_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    patient_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    status_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    code = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: true),
                    name_en = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    name_ar = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    name_fr = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    date = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    note = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    fee = table.Column<float>(type: "real", nullable: false),
                    color = table.Column<int>(type: "int", nullable: true),
                    posted_date = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    is_posted = table.Column<bool>(type: "bit", nullable: false),
                    created_by_provider_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    updated_by_provider_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    deleted_by_provider_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_services", x => x.id);
                    table.ForeignKey(
                        name: "FK_services_created_by_provider",
                        column: x => x.created_by_provider_id,
                        principalTable: "providers",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_services_deleted_by_provider",
                        column: x => x.deleted_by_provider_id,
                        principalTable: "providers",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_services_patient",
                        column: x => x.patient_id,
                        principalTable: "patients",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_services_provider",
                        column: x => x.provider_id,
                        principalTable: "providers",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_services_status",
                        column: x => x.status_id,
                        principalTable: "service_statuses",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_services_updated_by_provider",
                        column: x => x.updated_by_provider_id,
                        principalTable: "providers",
                        principalColumn: "id");
                });

            migrationBuilder.CreateIndex(
                name: "UX_appointment_types_customer_id_core_id",
                table: "appointment_types",
                columns: new[] { "customer_id", "core_id" },
                unique: true,
                filter: "([core_id] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_appointments_created_by_provider_id",
                table: "appointments",
                column: "created_by_provider_id");

            migrationBuilder.CreateIndex(
                name: "IX_appointments_deleted_by_provider_id",
                table: "appointments",
                column: "deleted_by_provider_id");

            migrationBuilder.CreateIndex(
                name: "IX_appointments_location_id",
                table: "appointments",
                column: "location_id");

            migrationBuilder.CreateIndex(
                name: "IX_appointments_patient_id",
                table: "appointments",
                column: "patient_id");

            migrationBuilder.CreateIndex(
                name: "IX_appointments_provider_id",
                table: "appointments",
                column: "provider_id");

            migrationBuilder.CreateIndex(
                name: "IX_appointments_type_id",
                table: "appointments",
                column: "type_id");

            migrationBuilder.CreateIndex(
                name: "IX_appointments_updated_by_provider_id",
                table: "appointments",
                column: "updated_by_provider_id");

            migrationBuilder.CreateIndex(
                name: "UX_appointments_customer_id_core_id",
                table: "appointments",
                columns: new[] { "customer_id", "core_id" },
                unique: true,
                filter: "([core_id] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "UX_blood_types_customer_id_core_id",
                table: "blood_types",
                columns: new[] { "customer_id", "core_id" },
                unique: true,
                filter: "([core_id] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "UX_currencies_customer_id_core_id",
                table: "currencies",
                columns: new[] { "customer_id", "core_id" },
                unique: true,
                filter: "([core_id] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "UX_genders_customer_id_core_id",
                table: "genders",
                columns: new[] { "customer_id", "core_id" },
                unique: true,
                filter: "([core_id] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "UX_locations_customer_id_core_id",
                table: "locations",
                columns: new[] { "customer_id", "core_id" },
                unique: true,
                filter: "([core_id] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_patients_created_by_provider_id",
                table: "patients",
                column: "created_by_provider_id");

            migrationBuilder.CreateIndex(
                name: "IX_patients_currency_id",
                table: "patients",
                column: "currency_id");

            migrationBuilder.CreateIndex(
                name: "IX_patients_deleted_by_provider_id",
                table: "patients",
                column: "deleted_by_provider_id");

            migrationBuilder.CreateIndex(
                name: "IX_patients_person_id",
                table: "patients",
                column: "person_id");

            migrationBuilder.CreateIndex(
                name: "IX_patients_updated_by_provider_id",
                table: "patients",
                column: "updated_by_provider_id");

            migrationBuilder.CreateIndex(
                name: "UX_patients_customer_id_core_id",
                table: "patients",
                columns: new[] { "customer_id", "core_id" },
                unique: true,
                filter: "([core_id] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "UX_payment_methods_customer_id_core_id",
                table: "payment_methods",
                columns: new[] { "customer_id", "core_id" },
                unique: true,
                filter: "([core_id] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "UX_payment_statuses_customer_id_core_id",
                table: "payment_statuses",
                columns: new[] { "customer_id", "core_id" },
                unique: true,
                filter: "([core_id] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "UX_payment_types_customer_id_core_id",
                table: "payment_types",
                columns: new[] { "customer_id", "core_id" },
                unique: true,
                filter: "([core_id] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_payments_created_by_provider_id",
                table: "payments",
                column: "created_by_provider_id");

            migrationBuilder.CreateIndex(
                name: "IX_payments_currency_id",
                table: "payments",
                column: "currency_id");

            migrationBuilder.CreateIndex(
                name: "IX_payments_deleted_by_provider_id",
                table: "payments",
                column: "deleted_by_provider_id");

            migrationBuilder.CreateIndex(
                name: "IX_payments_method_id",
                table: "payments",
                column: "method_id");

            migrationBuilder.CreateIndex(
                name: "IX_payments_patient_id",
                table: "payments",
                column: "patient_id");

            migrationBuilder.CreateIndex(
                name: "IX_payments_provider_id",
                table: "payments",
                column: "provider_id");

            migrationBuilder.CreateIndex(
                name: "IX_payments_status_id",
                table: "payments",
                column: "status_id");

            migrationBuilder.CreateIndex(
                name: "IX_payments_type_id",
                table: "payments",
                column: "type_id");

            migrationBuilder.CreateIndex(
                name: "IX_payments_updated_by_provider_id",
                table: "payments",
                column: "updated_by_provider_id");

            migrationBuilder.CreateIndex(
                name: "UX_payments_customer_id_core_id",
                table: "payments",
                columns: new[] { "customer_id", "core_id" },
                unique: true,
                filter: "([core_id] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_persons_blood_type_id",
                table: "persons",
                column: "blood_type_id");

            migrationBuilder.CreateIndex(
                name: "IX_persons_created_by_provider_id",
                table: "persons",
                column: "created_by_provider_id");

            migrationBuilder.CreateIndex(
                name: "IX_persons_deleted_by_provider_id",
                table: "persons",
                column: "deleted_by_provider_id");

            migrationBuilder.CreateIndex(
                name: "IX_persons_gender_id",
                table: "persons",
                column: "gender_id");

            migrationBuilder.CreateIndex(
                name: "IX_persons_title_id",
                table: "persons",
                column: "title_id");

            migrationBuilder.CreateIndex(
                name: "IX_persons_updated_by_provider_id",
                table: "persons",
                column: "updated_by_provider_id");

            migrationBuilder.CreateIndex(
                name: "UX_persons_customer_id_core_id",
                table: "persons",
                columns: new[] { "customer_id", "core_id" },
                unique: true,
                filter: "([core_id] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_providers_person_id",
                table: "providers",
                column: "person_id");

            migrationBuilder.CreateIndex(
                name: "UX_providers_customer_id_core_id",
                table: "providers",
                columns: new[] { "customer_id", "core_id" },
                unique: true,
                filter: "([core_id] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_recalls_created_by_provider_id",
                table: "recalls",
                column: "created_by_provider_id");

            migrationBuilder.CreateIndex(
                name: "IX_recalls_deleted_by_provider_id",
                table: "recalls",
                column: "deleted_by_provider_id");

            migrationBuilder.CreateIndex(
                name: "IX_recalls_patient_id",
                table: "recalls",
                column: "patient_id");

            migrationBuilder.CreateIndex(
                name: "IX_recalls_provider_id",
                table: "recalls",
                column: "provider_id");

            migrationBuilder.CreateIndex(
                name: "IX_recalls_updated_by_provider_id",
                table: "recalls",
                column: "updated_by_provider_id");

            migrationBuilder.CreateIndex(
                name: "UX_recalls_customer_id_core_id",
                table: "recalls",
                columns: new[] { "customer_id", "core_id" },
                unique: true,
                filter: "([core_id] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "UX_service_statuses_customer_id_core_id",
                table: "service_statuses",
                columns: new[] { "customer_id", "core_id" },
                unique: true,
                filter: "([core_id] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_services_created_by_provider_id",
                table: "services",
                column: "created_by_provider_id");

            migrationBuilder.CreateIndex(
                name: "IX_services_deleted_by_provider_id",
                table: "services",
                column: "deleted_by_provider_id");

            migrationBuilder.CreateIndex(
                name: "IX_services_patient_id",
                table: "services",
                column: "patient_id");

            migrationBuilder.CreateIndex(
                name: "IX_services_provider_id",
                table: "services",
                column: "provider_id");

            migrationBuilder.CreateIndex(
                name: "IX_services_status_id",
                table: "services",
                column: "status_id");

            migrationBuilder.CreateIndex(
                name: "IX_services_updated_by_provider_id",
                table: "services",
                column: "updated_by_provider_id");

            migrationBuilder.CreateIndex(
                name: "UX_services_customer_id_core_id",
                table: "services",
                columns: new[] { "customer_id", "core_id" },
                unique: true,
                filter: "([core_id] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "UX_titles_customer_id_core_id",
                table: "titles",
                columns: new[] { "customer_id", "core_id" },
                unique: true,
                filter: "([core_id] IS NOT NULL)");

            migrationBuilder.AddForeignKey(
                name: "FK_appointments_created_by_provider",
                table: "appointments",
                column: "created_by_provider_id",
                principalTable: "providers",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_appointments_deleted_by_provider",
                table: "appointments",
                column: "deleted_by_provider_id",
                principalTable: "providers",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_appointments_provider",
                table: "appointments",
                column: "provider_id",
                principalTable: "providers",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_appointments_updated_by_provider",
                table: "appointments",
                column: "updated_by_provider_id",
                principalTable: "providers",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_appointments_patient",
                table: "appointments",
                column: "patient_id",
                principalTable: "patients",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_patients_created_by_provider",
                table: "patients",
                column: "created_by_provider_id",
                principalTable: "providers",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_patients_deleted_by_provider",
                table: "patients",
                column: "deleted_by_provider_id",
                principalTable: "providers",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_patients_updated_by_provider",
                table: "patients",
                column: "updated_by_provider_id",
                principalTable: "providers",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_patients_person",
                table: "patients",
                column: "person_id",
                principalTable: "persons",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_payments_created_by_provider",
                table: "payments",
                column: "created_by_provider_id",
                principalTable: "providers",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_payments_deleted_by_provider",
                table: "payments",
                column: "deleted_by_provider_id",
                principalTable: "providers",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_payments_provider",
                table: "payments",
                column: "provider_id",
                principalTable: "providers",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_payments_updated_by_provider",
                table: "payments",
                column: "updated_by_provider_id",
                principalTable: "providers",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_persons_created_by_provider",
                table: "persons",
                column: "created_by_provider_id",
                principalTable: "providers",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_persons_deleted_by_provider",
                table: "persons",
                column: "deleted_by_provider_id",
                principalTable: "providers",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_persons_updated_by_provider",
                table: "persons",
                column: "updated_by_provider_id",
                principalTable: "providers",
                principalColumn: "id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_persons_created_by_provider",
                table: "persons");

            migrationBuilder.DropForeignKey(
                name: "FK_persons_deleted_by_provider",
                table: "persons");

            migrationBuilder.DropForeignKey(
                name: "FK_persons_updated_by_provider",
                table: "persons");

            migrationBuilder.DropTable(
                name: "appointments");

            migrationBuilder.DropTable(
                name: "payments");

            migrationBuilder.DropTable(
                name: "recalls");

            migrationBuilder.DropTable(
                name: "services");

            migrationBuilder.DropTable(
                name: "locations");

            migrationBuilder.DropTable(
                name: "appointment_types");

            migrationBuilder.DropTable(
                name: "payment_methods");

            migrationBuilder.DropTable(
                name: "payment_statuses");

            migrationBuilder.DropTable(
                name: "payment_types");

            migrationBuilder.DropTable(
                name: "patients");

            migrationBuilder.DropTable(
                name: "service_statuses");

            migrationBuilder.DropTable(
                name: "currencies");

            migrationBuilder.DropTable(
                name: "providers");

            migrationBuilder.DropTable(
                name: "persons");

            migrationBuilder.DropTable(
                name: "blood_types");

            migrationBuilder.DropTable(
                name: "genders");

            migrationBuilder.DropTable(
                name: "titles");
        }
    }
}
