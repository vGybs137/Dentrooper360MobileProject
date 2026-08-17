using System.Text.Json;
using Clinic.Domain.Enums;
using Clinic.Sync.Common.Records;
using Clinic.Sync.Mobile.Pull.Abstraction;
using Clinic.Sync.Mobile.Pull.Helpers;
using Clinic.Sync.Mobile.Pull.Records;
using Xunit;

namespace Clinic.Tests.Contracts;

public sealed class MobilePullChangeMergerTests
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
    };

    [Fact]
    public void Merge_DeduplicatesDuplicateRecordIds()
    {
        var target = new SyncTableChanges
        {
            Created =
            [
                JsonSerializer.SerializeToElement(
                    new MobilePullLocationRecord { Id = "a", NameEn = "Alpha" },
                    JsonOptions)
            ]
        };

        MobilePullChangeMerger.Merge(
            target,
            [
                new MobilePullTableChange<MobilePullLocationRecord>(
                    SyncEntityOperation.Created,
                    new MobilePullLocationRecord { Id = "a", NameEn = "Alpha duplicate" },
                    null),
                new MobilePullTableChange<MobilePullLocationRecord>(
                    SyncEntityOperation.Created,
                    new MobilePullLocationRecord { Id = "b", NameEn = "Beta" },
                    null)
            ],
            JsonOptions);

        Assert.Equal(2, target.Created.Count);
        Assert.Empty(target.Updated);
        Assert.Empty(target.Deleted);
    }

    [Fact]
    public void Merge_DeletedRemovesExistingCreatedOrUpdatedEntry()
    {
        var target = new SyncTableChanges
        {
            Created =
            [
                JsonSerializer.SerializeToElement(
                    new MobilePullLocationRecord { Id = "a", NameEn = "Alpha" },
                    JsonOptions)
            ],
            Updated =
            [
                JsonSerializer.SerializeToElement(
                    new MobilePullLocationRecord { Id = "b", NameEn = "Beta" },
                    JsonOptions)
            ]
        };

        MobilePullChangeMerger.Merge(
            target,
            [new MobilePullTableChange<MobilePullLocationRecord>(SyncEntityOperation.Deleted, null, "a")],
            JsonOptions);

        Assert.Empty(target.Created);
        Assert.Single(target.Updated);
        Assert.Single(target.Deleted);
    }
}
