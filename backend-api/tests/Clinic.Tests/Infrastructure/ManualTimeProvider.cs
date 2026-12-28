namespace Clinic.Tests.Infrastructure;

public sealed class ManualTimeProvider(DateTimeOffset initialUtcNow) : TimeProvider
{
    private long _utcTicks = initialUtcNow.ToUniversalTime().UtcTicks;

    public override DateTimeOffset GetUtcNow() =>
        new(Interlocked.Read(ref _utcTicks), TimeSpan.Zero);

    public void SetUtcNow(DateTimeOffset utcNow) =>
        Interlocked.Exchange(ref _utcTicks, utcNow.ToUniversalTime().UtcTicks);

    public DateTimeOffset Advance(TimeSpan delta)
    {
        long next = Interlocked.Add(ref _utcTicks, delta.Ticks);
        return new DateTimeOffset(next, TimeSpan.Zero);
    }
}
