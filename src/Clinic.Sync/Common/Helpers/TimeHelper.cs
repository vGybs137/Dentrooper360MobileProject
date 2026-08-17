namespace Clinic.Sync.Common.Helpers;

public static class TimeHelper
{
    public static readonly DateTimeOffset UnixEpoch = DateTimeOffset.UnixEpoch;

    public static long ToUnixMilliseconds(DateTimeOffset value)
    {
        return value.ToUnixTimeMilliseconds();
    }

    public static DateTimeOffset FromUnixMilliseconds(long unixMilliseconds)
    {
        return DateTimeOffset.FromUnixTimeMilliseconds(unixMilliseconds);
    }

    public static DateTimeOffset FromLastPulledAt(long? lastPulledAt)
    {
        if (lastPulledAt is null or <= 0)
            return UnixEpoch;

        return FromUnixMilliseconds(lastPulledAt.Value);
    }

    public static bool IsFirstSync(long? lastPulledAt)
    {
        return lastPulledAt is null or <= 0;
    }
}
