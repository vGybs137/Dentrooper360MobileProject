using System.Text.Json;
using System.Text.Json.Serialization;
using Dentrooper360SyncService.Sync.Core.FirstSync.Abstraction;
using Dentrooper360SyncService.Sync.Core.FirstSync.Context;
using Dentrooper360SyncService.Sync.Registry;

namespace Dentrooper360SyncService.Sync.Core.FirstSync.State;

public sealed class FileCoreFirstSyncStateStore : ICoreFirstSyncStateStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    public CoreFirstSyncState Read(TenantRegistration registration)
    {
        ArgumentNullException.ThrowIfNull(registration);

        var path = TenantLayout.FirstSyncStatePath(registration.ConfigDirectory);
        if (!File.Exists(path))
        {
            return new CoreFirstSyncState
            {
                Status = CoreFirstSyncStatus.Pending,
                UpdatedAt = DateTimeOffset.UtcNow,
            };
        }

        try
        {
            var json = File.ReadAllText(path);
            var state = JsonSerializer.Deserialize<CoreFirstSyncState>(json, JsonOptions);
            return state ?? new CoreFirstSyncState { Status = CoreFirstSyncStatus.Pending };
        }
        catch (Exception)
        {
            return new CoreFirstSyncState
            {
                Status = CoreFirstSyncStatus.Pending,
                UpdatedAt = DateTimeOffset.UtcNow,
                LastError = "First-sync state file could not be read; treating as pending.",
            };
        }
    }

    public void Write(TenantRegistration registration, CoreFirstSyncState state)
    {
        ArgumentNullException.ThrowIfNull(registration);
        ArgumentNullException.ThrowIfNull(state);

        Directory.CreateDirectory(registration.ConfigDirectory);
        var path = TenantLayout.FirstSyncStatePath(registration.ConfigDirectory);
        state.UpdatedAt = DateTimeOffset.UtcNow;
        var json = JsonSerializer.Serialize(state, JsonOptions) + Environment.NewLine;
        File.WriteAllText(path, json);
    }
}
