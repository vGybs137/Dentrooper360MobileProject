using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinic.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAuditFieldsForTitlesTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "created_at",
                table: "titles",
                type: "datetimeoffset",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<string>(
                name: "created_by_provider_id",
                table: "titles",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                table: "titles",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "deleted_by_provider_id",
                table: "titles",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "updated_at",
                table: "titles",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "updated_by_provider_id",
                table: "titles",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_titles_created_by_provider_id",
                table: "titles",
                column: "created_by_provider_id");

            migrationBuilder.CreateIndex(
                name: "IX_titles_deleted_by_provider_id",
                table: "titles",
                column: "deleted_by_provider_id");

            migrationBuilder.CreateIndex(
                name: "IX_titles_updated_by_provider_id",
                table: "titles",
                column: "updated_by_provider_id");

            migrationBuilder.AddForeignKey(
                name: "FK_titles_created_by_provider",
                table: "titles",
                column: "created_by_provider_id",
                principalTable: "providers",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_titles_deleted_by_provider",
                table: "titles",
                column: "deleted_by_provider_id",
                principalTable: "providers",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_titles_updated_by_provider",
                table: "titles",
                column: "updated_by_provider_id",
                principalTable: "providers",
                principalColumn: "id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_titles_created_by_provider",
                table: "titles");

            migrationBuilder.DropForeignKey(
                name: "FK_titles_deleted_by_provider",
                table: "titles");

            migrationBuilder.DropForeignKey(
                name: "FK_titles_updated_by_provider",
                table: "titles");

            migrationBuilder.DropIndex(
                name: "IX_titles_created_by_provider_id",
                table: "titles");

            migrationBuilder.DropIndex(
                name: "IX_titles_deleted_by_provider_id",
                table: "titles");

            migrationBuilder.DropIndex(
                name: "IX_titles_updated_by_provider_id",
                table: "titles");

            migrationBuilder.DropColumn(
                name: "created_at",
                table: "titles");

            migrationBuilder.DropColumn(
                name: "created_by_provider_id",
                table: "titles");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                table: "titles");

            migrationBuilder.DropColumn(
                name: "deleted_by_provider_id",
                table: "titles");

            migrationBuilder.DropColumn(
                name: "updated_at",
                table: "titles");

            migrationBuilder.DropColumn(
                name: "updated_by_provider_id",
                table: "titles");
        }
    }
}
