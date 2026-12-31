using Clinic.Contracts.Sync.Mobile.Push;
using Clinic.Contracts.Sync.Core.Push;
using Clinic.Contracts.Sync.Common;
using System.Text.Json;
using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Infrastructure.Repositories.Sync.Core.Pull;
using Clinic.Sync.Common.Records;
using Clinic.Sync.Core.Push.Records;
using Clinic.Sync.Core.Push.Validation;
using Clinic.Sync.Mobile.Push.Records;
using Clinic.Sync.Mobile.Push.Validation;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Clinic.Tests.Sync;

public sealed class Phase3PerformanceTests
{
    [Fact]
    public void Incremental_push_rejects_more_than_the_first_sync_row_cap()
    {
        var oversized = Changes(CorePushRequestPayloadValidator.MaxRecordCount + 1);
        var core = new CorePushRequestPayloadValidator().Validate(new CorePushRequestPayload
        {
            CustomerId = "11111111-1111-1111-1111-111111111111",
            BatchId = "22222222-2222-2222-2222-222222222222",
            Changes = oversized,
        });
        var mobile = new MobilePushRequestPayloadValidator().Validate(new MobilePushRequestPayload
        {
            CustomerId = "11111111-1111-1111-1111-111111111111",
            Changes = oversized,
        });

        Assert.Contains(core.Errors, error => error.ErrorCode == "PUSH_CHANGES_TOO_LARGE");
        Assert.Contains(mobile.Errors, error => error.ErrorCode == "PUSH_CHANGES_TOO_LARGE");

        var accepted = new CorePushRequestPayloadValidator().Validate(new CorePushRequestPayload
        {
            CustomerId = "11111111-1111-1111-1111-111111111111",
            BatchId = "22222222-2222-2222-2222-222222222222",
            Changes = Changes(2),
        });
        Assert.DoesNotContain(accepted.Errors, error => error.ErrorCode == "PUSH_CHANGES_TOO_LARGE");
    }

    [Fact]
    public async Task Open_pull_batch_reads_one_batch_page_from_sql()
    {
        await using var db = new ClinicDbContext(
            new DbContextOptionsBuilder<ClinicDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options);
        var customer = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var older = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var newer = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        var created = DateTimeOffset.Parse("2026-11-29T12:00:00Z");
        db.MobileSyncOutbox.AddRange(
            Row(customer, older, created, "1"),
            Row(customer, older, created.AddSeconds(1), "2"),
            Row(customer, older, created.AddSeconds(2), "3"),
            Row(customer, newer, created.AddMinutes(1), "9"));
        await db.SaveChangesAsync();

        var rows = await new CorePullOutboxRepository(db).LoadOpenBatchAsync(
            customer,
            [SyncEntityType.Patient],
            limit: 2,
            CancellationToken.None);

        Assert.Equal(2, rows.Count);
        Assert.All(rows, row => Assert.Equal(older, row.BatchId));
        Assert.Equal(["1", "2"], rows.Select(row => row.EntityId));
    }

    private static Dictionary<string, SyncTableChanges> Changes(int count) =>
        new()
        {
            ["patients"] = new SyncTableChanges
            {
                Created = Enumerable.Range(0, count)
                    .Select(index => JsonSerializer.SerializeToElement(new { id = index }))
                    .ToList(),
            },
        };

    private static MobileSyncOutbox Row(
        Guid customerId,
        Guid batchId,
        DateTimeOffset createdAt,
        string entityId) =>
        new()
        {
            Id = Guid.NewGuid(),
            CustomerId = customerId,
            EntityType = SyncEntityType.Patient,
            EntityId = entityId,
            Operation = SyncEntityOperation.Updated,
            Status = SyncOperationStatus.Processing,
            BatchId = batchId,
            CreatedAt = createdAt,
            OperatorId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
            OperatorCoreId = "op-phase3",
            OperatorSessionId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd"),
        };
}
