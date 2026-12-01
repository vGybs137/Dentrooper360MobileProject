using System.Text.Json;
using System.Text.Json.Serialization;
using Dentrooper360SyncService.Sync.Registry;

namespace Dentrooper360SyncService.Sync.Core.PersonPhotos;

public interface IPhotoSyncStateStore
{
    PhotoSyncState Read(TenantRegistration registration);

    void Write(TenantRegistration registration, PhotoSyncState state);
}

public sealed class FilePhotoSyncStateStore : IPhotoSyncStateStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    public PhotoSyncState Read(TenantRegistration registration)
    {
        var path = PhotoSyncStatePath(registration);
        if (!File.Exists(path))
            return new PhotoSyncState();

        try
        {
            var state = JsonSerializer.Deserialize<PhotoSyncState>(File.ReadAllText(path), JsonOptions) ?? new PhotoSyncState();
            state.RestoreLegacyUnresolved();
            return state;
        }
        catch (Exception)
        {
            return new PhotoSyncState
            {
                Status = PhotoSyncStatus.Failed,
                LastError = "Photo-sync state file could not be read.",
            };
        }
    }

    public void Write(TenantRegistration registration, PhotoSyncState state)
    {
        Directory.CreateDirectory(registration.ConfigDirectory);
        state.UpdatedAt = DateTimeOffset.UtcNow;
        File.WriteAllText(PhotoSyncStatePath(registration), JsonSerializer.Serialize(state, JsonOptions) + Environment.NewLine);
    }

    public static string PhotoSyncStatePath(TenantRegistration registration) =>
        Path.Combine(registration.ConfigDirectory, "photo-sync.state.json");
}
