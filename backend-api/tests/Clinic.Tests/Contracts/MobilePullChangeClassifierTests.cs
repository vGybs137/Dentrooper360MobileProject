using Clinic.Domain;
using Clinic.Domain.Enums;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Mobile.Pull.Helpers;
using Xunit;

namespace Clinic.Tests.Contracts;

public sealed class MobilePullChangeClassifierTests
{
    private sealed class AuditableStub : IAuditableEntity
    {
        public DateTimeOffset CreatedAt { get; set; }
        public DateTimeOffset? UpdatedAt { get; set; }
        public string? UpdatedByProviderId { get; set; }
        public DateTimeOffset? DeletedAt { get; set; }
        public string? DeletedByProviderId { get; set; }
        public DateTimeOffset LastSyncedAt { get; set; }
        public DateTimeOffset LastModifiedAt { get; set; }
    }

    [Fact]
    public void Classify_DeletedRow_ReturnsDeleted()
    {
        var entity = new AuditableStub
        {
            CreatedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero),
            DeletedAt = new DateTimeOffset(2026, 1, 3, 0, 0, 0, TimeSpan.Zero)
        };

        Assert.Equal(
            SyncEntityOperation.Deleted,
            MobilePullChangeClassifier.Classify(entity, new DateTimeOffset(2026, 1, 2, 0, 0, 0, TimeSpan.Zero)));
    }

    [Fact]
    public void Classify_NewRow_OnFirstSync_ReturnsCreated()
    {
        var entity = new AuditableStub
        {
            CreatedAt = new DateTimeOffset(2026, 1, 3, 0, 0, 0, TimeSpan.Zero)
        };

        Assert.Equal(
            SyncEntityOperation.Created,
            MobilePullChangeClassifier.Classify(entity, TimeHelper.UnixEpoch));
    }

    [Fact]
    public void Classify_NewRow_OnIncrementalSync_ReturnsUpdated()
    {
        var entity = new AuditableStub
        {
            CreatedAt = new DateTimeOffset(2026, 1, 3, 0, 0, 0, TimeSpan.Zero)
        };

        Assert.Equal(
            SyncEntityOperation.Updated,
            MobilePullChangeClassifier.Classify(entity, new DateTimeOffset(2026, 1, 2, 0, 0, 0, TimeSpan.Zero)));
    }

    [Fact]
    public void Classify_ExistingRow_ReturnsUpdated()
    {
        var entity = new AuditableStub
        {
            CreatedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)
        };

        Assert.Equal(
            SyncEntityOperation.Updated,
            MobilePullChangeClassifier.Classify(entity, new DateTimeOffset(2026, 1, 2, 0, 0, 0, TimeSpan.Zero)));
    }
}
