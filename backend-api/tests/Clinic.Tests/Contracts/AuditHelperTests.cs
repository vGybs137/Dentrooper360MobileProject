using Clinic.Domain;
using Clinic.Sync.Common.Helpers;
using Xunit;

namespace Clinic.Tests.Contracts;

public sealed class AuditHelperTests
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
    public void Touch_AssignsCursorWhenEntityIsNew()
    {
        var entity = new AuditableStub();
        var cursor = new DateTimeOffset(2026, 8, 17, 10, 0, 0, TimeSpan.Zero);

        DateTimeOffset stamped = AuditHelper.Touch(entity, ref cursor);

        Assert.Equal(new DateTimeOffset(2026, 8, 17, 10, 0, 0, TimeSpan.Zero), stamped);
        Assert.Equal(new DateTimeOffset(2026, 8, 17, 10, 0, 0, TimeSpan.Zero), entity.LastModifiedAt);
        Assert.Equal(new DateTimeOffset(2026, 8, 17, 10, 0, 0, 1, TimeSpan.Zero), cursor);
    }

    [Fact]
    public void Touch_BumpsPastExistingLastModifiedAt()
    {
        var entity = new AuditableStub
        {
            LastModifiedAt = new DateTimeOffset(2026, 8, 17, 10, 0, 5, TimeSpan.Zero)
        };
        var cursor = new DateTimeOffset(2026, 8, 17, 10, 0, 0, TimeSpan.Zero);

        DateTimeOffset stamped = AuditHelper.Touch(entity, ref cursor);

        Assert.Equal(new DateTimeOffset(2026, 8, 17, 10, 0, 5, 1, TimeSpan.Zero), stamped);
        Assert.Equal(new DateTimeOffset(2026, 8, 17, 10, 0, 5, 2, TimeSpan.Zero), cursor);
    }

    [Fact]
    public void Touch_AdvancesCursorForSequentialEntities()
    {
        var first = new AuditableStub();
        var second = new AuditableStub();
        var cursor = new DateTimeOffset(2026, 8, 17, 10, 0, 0, TimeSpan.Zero);

        AuditHelper.Touch(first, ref cursor);
        AuditHelper.Touch(second, ref cursor);

        Assert.Equal(new DateTimeOffset(2026, 8, 17, 10, 0, 0, TimeSpan.Zero), first.LastModifiedAt);
        Assert.Equal(new DateTimeOffset(2026, 8, 17, 10, 0, 0, 1, TimeSpan.Zero), second.LastModifiedAt);
    }
}
