using Clinic.Infrastructure.Repositories.Sync.Core.FirstSync.Helpers;
using Xunit;

namespace Clinic.Tests.Infrastructure;

public sealed class CoreFirstSyncBulkWriterTests
{
    private static readonly CoreFirstSyncBulkWriter.Column[] SampleColumns =
    [
        new("id", typeof(Guid)),
        new("customer_id", typeof(Guid)),
        new("core_id", typeof(string), 150),
        new("created_at", typeof(DateTimeOffset)),
        new("created_by_provider_id", typeof(string), 450),
        new("updated_at", typeof(DateTimeOffset))
    ];

    [Fact]
    public void BuildMergeSql_MatchesOnIdAndCustomerId()
    {
        string sql = CoreFirstSyncBulkWriter.BuildMergeSql("patients", "#stg_patients", SampleColumns);

        Assert.Contains("ON T.[id] = S.[id]", sql, StringComparison.Ordinal);
        Assert.Contains("AND T.[customer_id] = S.[customer_id]", sql, StringComparison.Ordinal);
        Assert.Contains("WHEN MATCHED THEN UPDATE SET", sql, StringComparison.Ordinal);
        Assert.Contains("T.[core_id] = S.[core_id]", sql, StringComparison.Ordinal);
        Assert.Contains("T.[updated_at] = S.[updated_at]", sql, StringComparison.Ordinal);
    }

    [Fact]
    public void BuildMergeSql_DoesNotUpdateCustomerIdOrCreateAudit()
    {
        string sql = CoreFirstSyncBulkWriter.BuildMergeSql("patients", "#stg_patients", SampleColumns);
        string updateSet = sql.Split("WHEN MATCHED THEN UPDATE SET", 2, StringSplitOptions.None)[1]
            .Split("WHEN NOT MATCHED THEN INSERT", 2, StringSplitOptions.None)[0];

        Assert.DoesNotContain("T.[customer_id]", updateSet, StringComparison.Ordinal);
        Assert.DoesNotContain("T.[created_at]", updateSet, StringComparison.Ordinal);
        Assert.DoesNotContain("T.[created_by_provider_id]", updateSet, StringComparison.Ordinal);
        Assert.Contains("WHEN NOT MATCHED THEN INSERT ([id], [customer_id]", sql, StringComparison.Ordinal);
    }

    [Fact]
    public void BuildMergeSql_RequiresIdAndCustomerIdColumns()
    {
        CoreFirstSyncBulkWriter.Column[] missingTenant =
        [
            new("id", typeof(Guid)),
            new("core_id", typeof(string), 150)
        ];

        Assert.Throws<InvalidOperationException>(() =>
            CoreFirstSyncBulkWriter.BuildMergeSql("patients", "#stg_patients", missingTenant));
    }

    [Fact]
    public void BuildCrossTenantGuardSql_ThrowsWhenIdOwnedByAnotherCustomer()
    {
        string sql = CoreFirstSyncBulkWriter.BuildCrossTenantGuardSql("patients", "#stg_patients");

        Assert.Contains("T.[id] = S.[id]", sql, StringComparison.Ordinal);
        Assert.Contains("T.[customer_id] <> S.[customer_id]", sql, StringComparison.Ordinal);
        Assert.Contains(
            $"THROW {CoreFirstSyncBulkWriter.CrossTenantIdConflictErrorNumber}",
            sql,
            StringComparison.Ordinal);
        Assert.Contains("belongs to another customer", sql, StringComparison.Ordinal);
    }
}
