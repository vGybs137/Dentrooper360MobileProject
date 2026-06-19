using Microsoft.EntityFrameworkCore.Migrations;
#nullable disable

namespace Clinic.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class UseSnakeCaseInPaymentTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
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

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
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
    }
}
