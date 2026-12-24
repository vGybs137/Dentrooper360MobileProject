using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Dentrooper360SyncService.Worker.Configuration;

namespace Dentrooper360SyncService.Worker.Clinic.Auth;

[SupportedOSPlatform("windows")]
public sealed class DpapiCoreAuthRefreshTokenStore : ICoreAuthRefreshTokenStore
{
    public const string FileName = "clinic-core-refresh.bin";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    private readonly string _directory;

    public DpapiCoreAuthRefreshTokenStore()
        : this(InstalledServiceSettings.DefaultDirectory)
    {
    }

    public DpapiCoreAuthRefreshTokenStore(string directory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        _directory = directory;
    }

    public CoreAuthPersistedRefresh? Read()
    {
        var path = Path.Combine(_directory, FileName);
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            var protectedBytes = File.ReadAllBytes(path);
            var json = Encoding.UTF8.GetString(
                ProtectedData.Unprotect(protectedBytes, null, DataProtectionScope.LocalMachine));
            return JsonSerializer.Deserialize<CoreAuthPersistedRefresh>(json, JsonOptions);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or CryptographicException or JsonException)
        {
            throw new InvalidOperationException("The clinic core refresh token could not be read.", ex);
        }
    }

    public void Write(CoreAuthPersistedRefresh value)
    {
        ArgumentNullException.ThrowIfNull(value);
        ArgumentException.ThrowIfNullOrWhiteSpace(value.ProductId);
        if (!value.IsBlocked)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(value.RefreshToken);
        }

        Directory.CreateDirectory(_directory);
        var path = Path.Combine(_directory, FileName);
        var json = JsonSerializer.Serialize(value, JsonOptions);
        var protectedBytes = ProtectedData.Protect(
            Encoding.UTF8.GetBytes(json),
            null,
            DataProtectionScope.LocalMachine);

        // Replace the file in one step so an interrupted write never leaves a truncated credential.
        var temporaryPath = Path.Combine(_directory, $"{FileName}.{Guid.NewGuid():N}.tmp");
        try
        {
            using (var stream = new FileStream(
                       temporaryPath,
                       FileMode.CreateNew,
                       FileAccess.Write,
                       FileShare.None,
                       bufferSize: 4096,
                       FileOptions.WriteThrough))
            {
                stream.Write(protectedBytes);
                stream.Flush(flushToDisk: true);
            }

            File.Move(temporaryPath, path, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new InvalidOperationException("The clinic core refresh token could not be written.", ex);
        }
        finally
        {
            TryDelete(temporaryPath);
        }
    }

    public void Delete()
    {
        var path = Path.Combine(_directory, FileName);
        if (!File.Exists(path))
        {
            return;
        }

        try
        {
            File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new InvalidOperationException("The clinic core refresh token could not be deleted.", ex);
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }
}
