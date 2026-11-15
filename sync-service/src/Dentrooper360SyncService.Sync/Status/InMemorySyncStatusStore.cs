using System.Collections.Concurrent;
using Dentrooper360SyncService.Sync.Orchestration;

namespace Dentrooper360SyncService.Sync.Status;

public sealed class InMemorySyncStatusStore : ISyncStatusStore
{
    private readonly object _gate = new();
    private readonly ConcurrentDictionary<string, Flight> _inFlight = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, Eligibility> _eligibility = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, SyncRunHistoryEntry> _lastResult = new(StringComparer.OrdinalIgnoreCase);
    private readonly LinkedList<SyncRunHistoryEntry> _history = new();
    private readonly int _maxHistory;

    public InMemorySyncStatusStore(int maxHistory = 100)
    {
        _maxHistory = Math.Max(1, maxHistory);
    }

    public void MarkStarted(string customerId, string tenantCode, DateTimeOffset startedAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(customerId);
        _inFlight[customerId] = new Flight(tenantCode, startedAt);
    }

    public void RecordResult(SyncRunResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        var entry = SyncRunHistoryEntry.FromResult(result);
        _inFlight.TryRemove(result.CustomerId, out _);
        _lastResult[result.CustomerId] = entry;

        lock (_gate)
        {
            _history.AddFirst(entry);
            while (_history.Count > _maxHistory)
            {
                _history.RemoveLast();
            }
        }
    }

    public void RecordEligibility(
        string customerId,
        bool canSync,
        string? reason,
        string? licensedCustomerId = null,
        string? licensedProductId = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(customerId);
        _eligibility[customerId] = new Eligibility(
            canSync,
            reason,
            licensedCustomerId,
            licensedProductId,
            DateTimeOffset.UtcNow);
    }

    public SyncStatusSnapshot GetSnapshot(int historyLimit = 50)
    {
        var limit = Math.Max(0, historyLimit);
        List<SyncRunHistoryEntry> history;
        lock (_gate)
        {
            history = _history.Take(limit).ToList();
        }

        var customerIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var key in _inFlight.Keys)
        {
            customerIds.Add(key);
        }

        foreach (var key in _eligibility.Keys)
        {
            customerIds.Add(key);
        }

        foreach (var key in _lastResult.Keys)
        {
            customerIds.Add(key);
        }

        var tenants = customerIds
            .OrderBy(id => id, StringComparer.OrdinalIgnoreCase)
            .Select(BuildTenantStatus)
            .ToArray();

        return new SyncStatusSnapshot(
            DateTimeOffset.UtcNow,
            _inFlight.Keys.OrderBy(id => id, StringComparer.OrdinalIgnoreCase).ToArray(),
            tenants,
            history);
    }

    private TenantRuntimeStatus BuildTenantStatus(string customerId)
    {
        _inFlight.TryGetValue(customerId, out var flight);
        _eligibility.TryGetValue(customerId, out var eligibility);
        _lastResult.TryGetValue(customerId, out var last);

        return new TenantRuntimeStatus(
            customerId,
            flight is not null,
            flight?.StartedAt,
            eligibility?.CanSync,
            eligibility?.Reason,
            eligibility?.LicensedCustomerId,
            eligibility?.LicensedProductId,
            eligibility?.At,
            last);
    }

    private sealed record Flight(string TenantCode, DateTimeOffset StartedAt);

    private sealed record Eligibility(
        bool CanSync,
        string? Reason,
        string? LicensedCustomerId,
        string? LicensedProductId,
        DateTimeOffset At);
}
