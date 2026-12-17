using System.Text.Json;
using System.Text.Json.Serialization;
using Dentrooper360SyncService.Worker.Sync.Core.FirstSync.Abstraction;
using Dentrooper360SyncService.Worker.Sync.Core.FirstSync.Context;
using Dentrooper360SyncService.Sync.Registry;

namespace Dentrooper360SyncService.Worker.Sync.Core.FirstSync.State;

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
            return ReadFile(path) ?? new CoreFirstSyncState { Status = CoreFirstSyncStatus.Pending };
        }
        catch (Exception)
        {
            var backup = BackupPath(path);
            if (File.Exists(backup))
            {
                try
                {
                    var recovered = ReadFile(backup) ?? new CoreFirstSyncState();
                    recovered.Status = CoreFirstSyncStatus.Failed;
                    recovered.LastError = "FIRST_SYNC_STATE_UNREADABLE";
                    recovered.Blocked = false;
                    return recovered;
                }
                catch (Exception)
                {
                    // The backup is unreadable too. Fall through and stop the sync.
                }
            }

            return new CoreFirstSyncState
            {
                Status = CoreFirstSyncStatus.Failed,
                UpdatedAt = DateTimeOffset.UtcNow,
                Blocked = true,
                LastError = "FIRST_SYNC_STATE_UNREADABLE",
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
        var temporary = path + ".tmp";
        File.WriteAllText(temporary, json);
        if (File.Exists(path))
            File.Replace(temporary, path, BackupPath(path), ignoreMetadataErrors: true);
        else
            File.Move(temporary, path, overwrite: true);
    }

    private static CoreFirstSyncState? ReadFile(string path)
    {
        var json = File.ReadAllText(path);
        return JsonSerializer.Deserialize<CoreFirstSyncState>(json, JsonOptions);
    }

    private static string BackupPath(string path) => path + ".bak";
}
