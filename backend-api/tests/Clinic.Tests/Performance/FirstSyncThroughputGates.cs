namespace Clinic.Tests.Performance;

/// <summary>
/// Decision rule for the first-sync benchmark. Production flush size stays unchanged
/// until a SQL Server run records a winner here.
/// </summary>
public static class FirstSyncThroughputGates
{
    public const double ThroughputFraction = 0.8;

    /// <summary>
    /// Minimum relative gain before a packed request replaces one table per request.
    /// A smaller gap is inside the noise of a three-run median.
    /// </summary>
    public const double PackedGainFloor = 0.05;

    public static readonly TimeSpan LatencyGate = TimeSpan.FromSeconds(15);

    public const long WorkingSetGateBytes = 100L * 1024 * 1024;

    public static int? SelectFlushSize(IReadOnlyList<FlushMeasurement> measurements)
    {
        ArgumentNullException.ThrowIfNull(measurements);

        List<FlushMeasurement> legal = [.. measurements.Where(IsInsideGates)];
        if (legal.Count == 0)
            return null;

        double bestRowsPerSecond = legal.Max(measurement => measurement.MedianRowsPerSecond);
        double cutoff = bestRowsPerSecond * ThroughputFraction;

        return legal
            .Where(measurement => measurement.MedianRowsPerSecond >= cutoff)
            .MinBy(measurement => measurement.FlushSize)!
            .FlushSize;
    }

    /// <summary>
    /// Packed wins when it stays inside the gates and beats one table per request
    /// by at least <see cref="PackedGainFloor"/>.
    /// </summary>
    public static bool PreferPackedRequest(FlushMeasurement oneTablePerRequest, FlushMeasurement packedRequest)
    {
        ArgumentNullException.ThrowIfNull(oneTablePerRequest);
        ArgumentNullException.ThrowIfNull(packedRequest);

        if (!IsInsideGates(packedRequest) || oneTablePerRequest.MedianRowsPerSecond <= 0)
            return false;

        double gain = (packedRequest.MedianRowsPerSecond - oneTablePerRequest.MedianRowsPerSecond)
            / oneTablePerRequest.MedianRowsPerSecond;
        return gain >= PackedGainFloor;
    }

    public static bool IsInsideGates(FlushMeasurement measurement)
    {
        ArgumentNullException.ThrowIfNull(measurement);

        return measurement.P95Elapsed < LatencyGate
            && measurement.MedianWorkingSetDeltaBytes < WorkingSetGateBytes;
    }

    public static FlushMeasurement Summarize(int flushSize, int rowCount, IReadOnlyList<FlushRun> runs)
    {
        ArgumentNullException.ThrowIfNull(runs);
        if (runs.Count == 0)
            throw new ArgumentException("At least one run is required.", nameof(runs));

        TimeSpan[] elapsed = [.. runs.Select(run => run.Elapsed).OrderBy(time => time)];
        TimeSpan medianElapsed = elapsed[elapsed.Length / 2];
        long[] workingSets = [.. runs.Select(run => run.WorkingSetDeltaBytes).OrderBy(value => value)];
        long[] allocated = [.. runs.Select(run => run.AllocatedBytes).OrderBy(value => value)];

        return new FlushMeasurement(
            flushSize,
            rowCount,
            MedianRowsPerSecond: rowCount / medianElapsed.TotalSeconds,
            MedianElapsed: medianElapsed,
            P95Elapsed: Percentile(elapsed, 0.95),
            MedianWorkingSetDeltaBytes: workingSets[workingSets.Length / 2],
            MaxWorkingSetDeltaBytes: workingSets[^1],
            MedianAllocatedBytes: allocated[allocated.Length / 2],
            MedianLogBytes: MedianNullable(runs.Select(run => run.LogBytes)),
            MaxLockEscalations: runs.Max(run => run.LockEscalations),
            MedianTempDbKilobytes: MedianNullable(runs.Select(run => run.TempDbKilobytes)),
            MedianSqlCpuMilliseconds: MedianNullable(runs.Select(run => run.SqlCpuMilliseconds)));
    }

    public static TimeSpan Percentile(IReadOnlyList<TimeSpan> orderedSamples, double percentile)
    {
        ArgumentNullException.ThrowIfNull(orderedSamples);
        if (orderedSamples.Count == 0)
            throw new ArgumentException("At least one sample is required.", nameof(orderedSamples));

        int index = (int)Math.Ceiling(percentile * orderedSamples.Count) - 1;
        return orderedSamples[Math.Clamp(index, 0, orderedSamples.Count - 1)];
    }

    private static long? MedianNullable(IEnumerable<long?> values)
    {
        long[] present = [.. values.Where(value => value is not null).Select(value => value!.Value).OrderBy(value => value)];
        if (present.Length == 0)
            return null;

        return present[present.Length / 2];
    }
}

public sealed record FlushRun(
    TimeSpan Elapsed,
    long AllocatedBytes,
    long WorkingSetDeltaBytes,
    long? LogBytes,
    long? LockEscalations,
    long? TempDbKilobytes,
    long? SqlCpuMilliseconds);

public sealed record FlushMeasurement(
    int FlushSize,
    int RowCount,
    double MedianRowsPerSecond,
    TimeSpan MedianElapsed,
    TimeSpan P95Elapsed,
    long MedianWorkingSetDeltaBytes,
    long MaxWorkingSetDeltaBytes,
    long MedianAllocatedBytes,
    long? MedianLogBytes,
    long? MaxLockEscalations,
    long? MedianTempDbKilobytes,
    long? MedianSqlCpuMilliseconds);
