using Dentrooper360SyncService.Worker.Licensing.Validator;
using Dentrooper360SyncService.Sync.Scheduling;

namespace Dentrooper360SyncService.Worker.Licensing;

/// <summary>
/// Remembers a valid license for a short time. Invalid and unavailable results are not stored.
/// </summary>
public sealed class LicenseResultCache
{
    private readonly Dictionary<string, (TenantEligibilityResult Result, DateTimeOffset Expires)> _entries = new(StringComparer.OrdinalIgnoreCase);

    public bool TryGet(string key, DateTimeOffset now, out TenantEligibilityResult result)
    {
        if (_entries.TryGetValue(key, out var cached) && now < cached.Expires)
        {
            result = cached.Result;
            return true;
        }

        result = null!;
        return false;
    }

    public void Remember(
        string key,
        LicenseValidationStatus status,
        TenantEligibilityResult result,
        DateTimeOffset now,
        TimeSpan duration)
    {
        if (status == LicenseValidationStatus.Valid)
            _entries[key] = (result, now + duration);
        else
            _entries.Remove(key);
    }
}
