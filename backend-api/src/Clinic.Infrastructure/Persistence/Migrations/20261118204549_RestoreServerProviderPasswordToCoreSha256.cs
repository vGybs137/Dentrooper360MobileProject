using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinic.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class RestoreServerProviderPasswordToCoreSha256 : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.UpdateData(
            table: "providers",
            keyColumn: "id",
            keyValue: "00000000-0000-0000-0000-000000000000@0",
            column: "password",
            value: "b3eacd33433b31b5252351032c9b3e7a2e7aa7738d5decdf0dd6c62680853c06");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.UpdateData(
            table: "providers",
            keyColumn: "id",
            keyValue: "00000000-0000-0000-0000-000000000000@0",
            column: "password",
            value: "$argon2id$v=19$m=19456,t=2,p=1$stMq9ueWlrgHSC0mNdSQSQ$8o9PXTHxLiel-nZxIboSj2va4L4lOJtSF5kR7qm90yQ");
    }
}
