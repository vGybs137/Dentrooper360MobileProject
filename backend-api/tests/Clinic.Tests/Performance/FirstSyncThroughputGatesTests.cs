using Xunit;

namespace Clinic.Tests.Performance;

public sealed class FirstSyncThroughputGatesTests
{
    [Fact]
    public void Select_KeepsSmallestFlushWithinEightyPercentOfBestLegalRate()
    {
        FlushMeasurement[] measurements =
        [
            Sample(flushSize: 250, rowsPerSecond: 800),
            Sample(flushSize: 1000, rowsPerSecond: 1000),
            Sample(flushSize: 2000, rowsPerSecond: 1000)
        ];

        Assert.Equal(250, FirstSyncThroughputGates.SelectFlushSize(measurements));
    }

    [Fact]
    public void Select_SkipsSlowerFlushWhenItFallsUnderEightyPercent()
    {
        FlushMeasurement[] measurements =
        [
            Sample(flushSize: 250, rowsPerSecond: 799),
            Sample(flushSize: 1000, rowsPerSecond: 1000),
            Sample(flushSize: 2000, rowsPerSecond: 1100)
        ];

        Assert.Equal(1000, FirstSyncThroughputGates.SelectFlushSize(measurements));
    }

    [Fact]
    public void Select_DoesNotLetAnIllegalFastSizeRaiseTheBar()
    {
        FlushMeasurement[] measurements =
        [
            Sample(flushSize: 250, rowsPerSecond: 700),
            Sample(flushSize: 1000, rowsPerSecond: 900),
            Sample(flushSize: 2000, rowsPerSecond: 2000, p95: TimeSpan.FromSeconds(16))
        ];

        Assert.Equal(1000, FirstSyncThroughputGates.SelectFlushSize(measurements));
    }

    [Fact]
    public void Select_ReturnsNullWhenNoSizeMeetsTheGates()
    {
        FlushMeasurement[] measurements =
        [
            Sample(flushSize: 250, rowsPerSecond: 1000, workingSetBytes: 120L * 1024 * 1024),
            Sample(flushSize: 1000, rowsPerSecond: 1400, p95: TimeSpan.FromSeconds(15))
        ];

        Assert.Null(FirstSyncThroughputGates.SelectFlushSize(measurements));
    }

    [Fact]
    public void PreferPacked_RequiresAFasterResultInsideTheGates()
    {
        FlushMeasurement split = Sample(flushSize: 1000, rowsPerSecond: 500);
        FlushMeasurement fasterPacked = Sample(flushSize: 1000, rowsPerSecond: 650);
        FlushMeasurement noisePacked = Sample(flushSize: 1000, rowsPerSecond: 505);
        FlushMeasurement equalPacked = Sample(flushSize: 1000, rowsPerSecond: 500);
        FlushMeasurement slowPacked = Sample(flushSize: 1000, rowsPerSecond: 400);
        FlushMeasurement overLatency = Sample(flushSize: 1000, rowsPerSecond: 900, p95: TimeSpan.FromSeconds(15));

        Assert.True(FirstSyncThroughputGates.PreferPackedRequest(split, fasterPacked));
        Assert.False(FirstSyncThroughputGates.PreferPackedRequest(split, noisePacked));
        Assert.False(FirstSyncThroughputGates.PreferPackedRequest(split, equalPacked));
        Assert.False(FirstSyncThroughputGates.PreferPackedRequest(split, slowPacked));
        Assert.False(FirstSyncThroughputGates.PreferPackedRequest(split, overLatency));
    }

    [Fact]
    public void Summarize_UsesMedianRateAndUpperP95()
    {
        FlushRun[] runs =
        [
            Run(TimeSpan.FromSeconds(4)),
            Run(TimeSpan.FromSeconds(2)),
            Run(TimeSpan.FromSeconds(3))
        ];

        FlushMeasurement summary = FirstSyncThroughputGates.Summarize(1000, 2000, runs);

        Assert.Equal(TimeSpan.FromSeconds(3), summary.MedianElapsed);
        Assert.Equal(2000d / 3d, summary.MedianRowsPerSecond, precision: 6);
        Assert.Equal(TimeSpan.FromSeconds(4), summary.P95Elapsed);
        Assert.Equal(30L * 1024 * 1024, summary.MedianWorkingSetDeltaBytes);
    }

    private static FlushMeasurement Sample(
        int flushSize,
        double rowsPerSecond,
        TimeSpan? p95 = null,
        long workingSetBytes = 32L * 1024 * 1024)
    {
        return new FlushMeasurement(
            flushSize,
            RowCount: 2000,
            MedianRowsPerSecond: rowsPerSecond,
            MedianElapsed: TimeSpan.FromSeconds(1),
            P95Elapsed: p95 ?? TimeSpan.FromSeconds(2),
            MedianWorkingSetDeltaBytes: workingSetBytes,
            MaxWorkingSetDeltaBytes: workingSetBytes,
            MedianAllocatedBytes: 8L * 1024 * 1024,
            MedianLogBytes: null,
            MaxLockEscalations: null,
            MedianTempDbKilobytes: null,
            MedianSqlCpuMilliseconds: null);
    }

    private static FlushRun Run(TimeSpan elapsed) =>
        new(
            elapsed,
            AllocatedBytes: 1024,
            WorkingSetDeltaBytes: 30L * 1024 * 1024,
            LogBytes: 1000,
            LockEscalations: 0,
            TempDbKilobytes: 64,
            SqlCpuMilliseconds: 10);
}
