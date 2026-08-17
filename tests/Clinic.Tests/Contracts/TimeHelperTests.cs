using Clinic.Sync.Common.Helpers;
using Xunit;

namespace Clinic.Tests.Contracts;

public sealed class TimeHelperTests
{
    [Fact]
    public void FromLastPulledAt_NullOrZero_IsFirstSyncEpoch()
    {
        Assert.True(TimeHelper.IsFirstSync(null));
        Assert.True(TimeHelper.IsFirstSync(0));
        Assert.Equal(TimeHelper.UnixEpoch, TimeHelper.FromLastPulledAt(null));
        Assert.Equal(TimeHelper.UnixEpoch, TimeHelper.FromLastPulledAt(0));
    }

    [Fact]
    public void ToAndFromUnixMilliseconds_RoundTrip()
    {
        var original = new DateTimeOffset(2026, 8, 16, 9, 30, 0, TimeSpan.Zero);
        long unix = TimeHelper.ToUnixMilliseconds(original);

        Assert.Equal(original, TimeHelper.FromUnixMilliseconds(unix));
        Assert.False(TimeHelper.IsFirstSync(unix));
    }
}
