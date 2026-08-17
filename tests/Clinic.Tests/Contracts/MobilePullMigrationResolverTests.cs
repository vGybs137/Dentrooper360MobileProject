using System.Text.Json;
using Clinic.Sync.Common.Tables;
using Clinic.Sync.Mobile.Pull.Context;
using Clinic.Sync.Mobile.Pull.Helpers;
using Xunit;

namespace Clinic.Tests.Contracts;

public sealed class MobilePullMigrationResolverTests
{
    [Fact]
    public void Resolve_NullMigration_ReturnsEmptyState()
    {
        MobilePullMigrationState state = MobilePullMigrationResolver.Resolve(null, 3);

        Assert.False(state.HasWork);
        Assert.Empty(state.FullSyncTables);
        Assert.Empty(state.ColumnsByTable);
    }

    [Fact]
    public void Resolve_WhitelistsSupportedTablesAndColumns()
    {
        using JsonDocument document = JsonDocument.Parse(
            """
            {
              "from": 1,
              "tables": ["recalls", "titles"],
              "columns": [
                {
                  "table": "patients",
                  "columns": ["profile_photo", "secret_field"]
                },
                {
                  "table": "genders",
                  "columns": ["name_en"]
                }
              ]
            }
            """);

        MobilePullMigrationState state = MobilePullMigrationResolver.Resolve(document.RootElement, 3);

        Assert.True(state.HasWork);
        Assert.Equal(1, state.FromSchemaVersion);
        Assert.Contains(SyncTableNames.Recalls, state.FullSyncTables);
        Assert.DoesNotContain("titles", state.FullSyncTables);
        Assert.True(state.TryGetColumns(SyncTableNames.Patients, out IReadOnlyList<string>? columns));
        Assert.Equal(["profile_photo"], columns);
        Assert.False(state.TryGetColumns("genders", out _));
    }
}
