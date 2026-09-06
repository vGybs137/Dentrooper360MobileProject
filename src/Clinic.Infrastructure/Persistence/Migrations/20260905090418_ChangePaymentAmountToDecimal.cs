using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinic.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ChangePaymentAmountToDecimal : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // CK_payments_amount exists in this database but is not modeled in EF.
            migrationBuilder.Sql(
                """
                DECLARE @checkSql nvarchar(max);

                SELECT @checkSql = cc.definition
                FROM sys.check_constraints AS cc
                WHERE cc.name = N'CK_payments_amount'
                  AND cc.parent_object_id = OBJECT_ID(N'[payments]');

                IF @checkSql IS NOT NULL
                    ALTER TABLE [payments] DROP CONSTRAINT [CK_payments_amount];

                ALTER TABLE [payments] ALTER COLUMN [amount] decimal(18,2) NOT NULL;

                IF @checkSql IS NOT NULL
                    EXEC(N'ALTER TABLE [payments] WITH CHECK ADD CONSTRAINT [CK_payments_amount] CHECK ' + @checkSql);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                DECLARE @checkSql nvarchar(max);

                SELECT @checkSql = cc.definition
                FROM sys.check_constraints AS cc
                WHERE cc.name = N'CK_payments_amount'
                  AND cc.parent_object_id = OBJECT_ID(N'[payments]');

                IF @checkSql IS NOT NULL
                    ALTER TABLE [payments] DROP CONSTRAINT [CK_payments_amount];

                ALTER TABLE [payments] ALTER COLUMN [amount] int NOT NULL;

                IF @checkSql IS NOT NULL
                    EXEC(N'ALTER TABLE [payments] WITH CHECK ADD CONSTRAINT [CK_payments_amount] CHECK ' + @checkSql);
                """);
        }
    }
}
