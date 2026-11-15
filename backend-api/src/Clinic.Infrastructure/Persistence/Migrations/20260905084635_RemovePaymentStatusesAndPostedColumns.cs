using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinic.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RemovePaymentStatusesAndPostedColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // This database never had IX_payments_status_id, and a previous
            // apply already dropped the FK and payment_statuses table.
            migrationBuilder.Sql(
                """
                IF EXISTS (
                    SELECT 1
                    FROM sys.foreign_keys
                    WHERE name = N'FK_payments_status'
                      AND parent_object_id = OBJECT_ID(N'[payments]'))
                BEGIN
                    ALTER TABLE [payments] DROP CONSTRAINT [FK_payments_status];
                END;

                IF OBJECT_ID(N'[payment_statuses]', N'U') IS NOT NULL
                BEGIN
                    DROP TABLE [payment_statuses];
                END;

                DECLARE @dropIndexSql nvarchar(max) = N'';
                SELECT @dropIndexSql = @dropIndexSql + N'DROP INDEX ' + QUOTENAME(i.name) + N' ON [payments];'
                FROM sys.indexes AS i
                INNER JOIN sys.index_columns AS ic
                    ON i.object_id = ic.object_id AND i.index_id = ic.index_id
                INNER JOIN sys.columns AS c
                    ON ic.object_id = c.object_id AND ic.column_id = c.column_id
                WHERE i.object_id = OBJECT_ID(N'[payments]')
                  AND c.name = N'status_id'
                  AND i.is_primary_key = 0
                  AND i.is_unique_constraint = 0;

                IF @dropIndexSql <> N''
                    EXEC sp_executesql @dropIndexSql;

                DECLARE @dropDefaultSql nvarchar(max) = N'';
                SELECT @dropDefaultSql = @dropDefaultSql +
                    N'ALTER TABLE [payments] DROP CONSTRAINT ' + QUOTENAME(dc.name) + N';'
                FROM sys.default_constraints AS dc
                INNER JOIN sys.columns AS c
                    ON dc.parent_object_id = c.object_id AND dc.parent_column_id = c.column_id
                WHERE dc.parent_object_id = OBJECT_ID(N'[payments]')
                  AND c.name IN (N'is_posted', N'posted_date', N'status_id');

                IF @dropDefaultSql <> N''
                    EXEC sp_executesql @dropDefaultSql;

                IF COL_LENGTH(N'payments', N'is_posted') IS NOT NULL
                    ALTER TABLE [payments] DROP COLUMN [is_posted];

                IF COL_LENGTH(N'payments', N'posted_date') IS NOT NULL
                    ALTER TABLE [payments] DROP COLUMN [posted_date];

                IF COL_LENGTH(N'payments', N'status_id') IS NOT NULL
                    ALTER TABLE [payments] DROP COLUMN [status_id];
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "is_posted",
                table: "payments",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "posted_date",
                table: "payments",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "status_id",
                table: "payments",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "payment_statuses",
                columns: table => new
                {
                    id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    created_by_provider_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    deleted_by_provider_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    updated_by_provider_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    core_id = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    customer_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    deleted_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    last_modified_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    last_synced_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    name_ar = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    name_en = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    name_fr = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_payment_statuses", x => x.id);
                    table.ForeignKey(
                        name: "FK_payment_statuses_created_by_provider",
                        column: x => x.created_by_provider_id,
                        principalTable: "providers",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_payment_statuses_deleted_by_provider",
                        column: x => x.deleted_by_provider_id,
                        principalTable: "providers",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_payment_statuses_updated_by_provider",
                        column: x => x.updated_by_provider_id,
                        principalTable: "providers",
                        principalColumn: "id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_payments_status_id",
                table: "payments",
                column: "status_id");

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
                name: "UX_payment_statuses_customer_id_core_id",
                table: "payment_statuses",
                columns: new[] { "customer_id", "core_id" },
                unique: true,
                filter: "([core_id] IS NOT NULL)");

            migrationBuilder.AddForeignKey(
                name: "FK_payments_status",
                table: "payments",
                column: "status_id",
                principalTable: "payment_statuses",
                principalColumn: "id");
        }
    }
}
