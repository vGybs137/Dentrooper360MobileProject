using System.Text.Json;
using System.Text.Json.Serialization;
using Dentrooper360SyncService.Sync.Registry;

namespace Dentrooper360SyncService.Worker.Clinic.Auth;

public sealed class FileCoreInstallationIdStore : ICoreInstallationIdStore
{
    public const string FileName = TenantLayout.CoreInstallationFileName;

    private static readonly object CreationLock = new();

    private readonly string _directory;

    public FileCoreInstallationIdStore(string directory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        _directory = directory;
    }

    public string GetOrCreate()
    {
        var path = Path.Combine(_directory, FileName);
        lock (CreationLock)
        {
            var existing = Read(path);
            if (existing is not null)
            {
                return existing;
            }

            Directory.CreateDirectory(_directory);
            var created = Guid.NewGuid().ToString("D");
            var json = JsonSerializer.Serialize(new InstallationFile
            {
                InstallationId = created,
                CreatedAt = DateTimeOffset.UtcNow,
            });

            var temporaryPath = Path.Combine(_directory, $"{FileName}.{Guid.NewGuid():N}.tmp");
            try
            {
                File.WriteAllText(temporaryPath, json);
                File.Move(temporaryPath, path, overwrite: false);
                return created;
            }
            catch (IOException) when (File.Exists(path))
            {
                return Read(path)
                    ?? throw new InvalidOperationException("The Core installation identifier could not be created.");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                throw new InvalidOperationException("The Core installation identifier could not be created.", ex);
            }
            finally
            {
                if (File.Exists(temporaryPath))
                {
                    File.Delete(temporaryPath);
                }
            }
        }
    }

    private static string? Read(string path)
    {
        if (!File.Exists(path))
        {
            return null;
        }

        InstallationFile? file;
        try
        {
            file = JsonSerializer.Deserialize<InstallationFile>(File.ReadAllText(path));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            throw new InvalidOperationException("The Core installation identifier could not be read.", ex);
        }

        if (file?.InstallationId is not { } text || !Guid.TryParse(text, out var id) || id == Guid.Empty)
        {
            throw new InvalidOperationException("The Core installation identifier file is invalid.");
        }

        return id.ToString("D");
    }

    private sealed class InstallationFile
    {
        [JsonPropertyName("installation_id")]
        public string? InstallationId { get; init; }

        [JsonPropertyName("created_at")]
        public DateTimeOffset? CreatedAt { get; init; }
    }
}
