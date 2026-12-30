using Xunit;

namespace Clinic.Tests.Persistence;

/// <summary>
/// Non-destructive review of the regenerated P1-01 SQL Server migration source.
/// Does not apply the migration.
/// </summary>
public sealed class P101MigrationSourceReviewTests
{
    [Fact]
    public void RegeneratedMigration_RenamesLegacyRolesAndAddsRequiredSchema()
    {
        string source = File.ReadAllText(FindMigrationPath());

        Assert.Contains("RenameTable(", source, StringComparison.Ordinal);
        Assert.Contains("newName: \"legacy_roles\"", source, StringComparison.Ordinal);
        Assert.Contains("PK_legacy_roles", source, StringComparison.Ordinal);
        Assert.Contains("UX_legacy_roles_normalized_name", source, StringComparison.Ordinal);
        Assert.Contains("AK_providers_customer_id_id", source, StringComparison.Ordinal);
        Assert.Contains("AK_roles_customer_id_id", source, StringComparison.Ordinal);
        Assert.Contains("FK_operators_role_tenant", source, StringComparison.Ordinal);
        Assert.Contains("FK_operators_provider_tenant", source, StringComparison.Ordinal);
        Assert.Contains("FK_role_permissions_role_tenant", source, StringComparison.Ordinal);
        Assert.Contains("principalTable: \"legacy_roles\"", source, StringComparison.Ordinal);
        Assert.Contains("name = table.Column<string>(type: \"nvarchar(200)\", maxLength: 200, nullable: true)", source, StringComparison.Ordinal);
        Assert.Contains("description = table.Column<string>(type: \"nvarchar(max)\", nullable: true)", source, StringComparison.Ordinal);
        Assert.Contains("name: \"IX_operators_customer_id_username\"", source, StringComparison.Ordinal);
        Assert.DoesNotContain("DeleteData(", source, StringComparison.Ordinal);
        Assert.DoesNotContain("UX_operators_customer_id_username", source, StringComparison.Ordinal);
        Assert.Contains("newName: \"roles\"", source, StringComparison.Ordinal);
        Assert.Contains("principalTable: \"roles\"", source, StringComparison.Ordinal);
    }

    private static string FindMigrationPath()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null)
        {
            string migrations = Path.Combine(
                directory.FullName,
                "src",
                "Clinic.Infrastructure",
                "Persistence",
                "Migrations");
            if (Directory.Exists(migrations))
            {
                string[] matches = Directory.GetFiles(migrations, "*_AddOperatorsRolesAndRolePermissions.cs");
                Assert.Single(matches);
                return matches[0];
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException("Could not locate the P1-01 migration source.");
    }
}
