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
        ArgumentException.ThrowIfNullOrWhiteSpace(value.RefreshToken);
        ArgumentException.ThrowIfNullOrWhiteSpace(value.ProductId);

        Directory.CreateDirectory(_directory);
        var path = Path.Combine(_directory, FileName);
        var json = JsonSerializer.Serialize(value, JsonOptions);
        var protectedBytes = ProtectedData.Protect(
            Encoding.UTF8.GetBytes(json),
            null,
            DataProtectionScope.LocalMachine);

        try
        {
            File.WriteAllBytes(path, protectedBytes);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new InvalidOperationException("The clinic core refresh token could not be written.", ex);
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
}
