using Clinic.Contracts.Sync.Mobile.Pull;
using Clinic.Contracts.Sync.Common;
using System.Text.Json;
using Clinic.Domain.Enums;
using Clinic.Sync.Common.Records;
using Clinic.Sync.Common.Serialization;
using Clinic.Sync.Mobile.Pull.Abstraction;
using Clinic.Sync.Mobile.Pull.Helpers;
using Xunit;

namespace Clinic.Tests.Sync;

public sealed class MobilePullChangeMergerTests
{
    private static readonly JsonSerializerOptions JsonOptions = MobileSyncJsonSerializerOptions.Create();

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

    [Fact]
    public void Merge_OmitsProfilePhotoWhenThePageExcludedIt()
    {
        var target = new SyncTableChanges();
        var patientId = Guid.Parse("11111111-1111-1111-1111-111111111111");

        MobilePullChangeMerger.Merge(
            target,
            [
                new MobilePullTableChange<MobilePullPatientRecord>(
                    SyncEntityOperation.Created,
                    new MobilePullPatientRecord
                    {
                        Id = patientId,
                        FirstName = "Pat",
                        IsActive = true,
                        IncludeProfilePhoto = false,
                        ProfilePhoto = null
                    },
                    null)
            ],
            JsonOptions);

        Assert.False(target.Created[0].TryGetProperty("profile_photo", out _));
        Assert.Equal("Pat", target.Created[0].GetProperty("first_name").GetString());
    }

    [Fact]
    public void Merge_WritesNullProfilePhotoWhenThePageIncludedIt()
    {
        var target = new SyncTableChanges();

        MobilePullChangeMerger.Merge(
            target,
            [
                new MobilePullTableChange<MobilePullPatientRecord>(
                    SyncEntityOperation.Updated,
                    new MobilePullPatientRecord
                    {
                        Id = Guid.Parse("22222222-2222-2222-2222-222222222222"),
                        IsActive = true,
                        IncludeProfilePhoto = true,
                        ProfilePhoto = null
                    },
                    null)
            ],
            JsonOptions);

        Assert.Equal(JsonValueKind.Null, target.Updated[0].GetProperty("profile_photo").ValueKind);
    }
}
