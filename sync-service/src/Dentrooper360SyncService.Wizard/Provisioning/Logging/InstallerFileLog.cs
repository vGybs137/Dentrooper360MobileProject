using System.Text;

namespace Dentrooper360SyncService.Wizard.Provisioning.Logging;

/// <summary>
/// Writes setup diagnostics to <see cref="CoreSql.LogDirectory"/>. Burn Engine.Log alone
/// does not create files there, so failed installs previously left an empty Logs folder.
/// </summary>
internal static class InstallerFileLog
{
    private static readonly object Gate = new();
    private static string? _path;

    /// <summary>Override for unit tests. Defaults to <see cref="CoreSql.LogDirectory"/>.</summary>
    internal static string DirectoryPath { get; set; } = CoreSql.LogDirectory;

    internal static string? CurrentPath
    {
        get
        {
            lock (Gate)
            {
                return _path;
            }
        }
    }

    public static void Start(string? reason = null)
    {
        try
        {
            lock (Gate)
            {
                if (_path is not null)
                {
                    return;
                }

                Directory.CreateDirectory(DirectoryPath);
                if (string.Equals(DirectoryPath, CoreSql.LogDirectory, StringComparison.OrdinalIgnoreCase))
                {
                    RuntimeConfigStore.EnsureInstallerLogAccess();
                }

                _path = Path.Combine(DirectoryPath, $"setup-{DateTime.Now:yyyyMMdd-HHmmss}.log");
                var header = new StringBuilder()
                    .Append(DateTimeOffset.Now.ToString("yyyy-MM-dd HH:mm:ss.fff zzz"))
                    .Append(" Setup log started");
                if (!string.IsNullOrWhiteSpace(reason))
                {
                    header.Append(". ").Append(reason);
                }

                File.AppendAllText(_path, header.AppendLine().ToString(), Encoding.UTF8);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            // File logging must never block setup.
        }
    }

    public static void Write(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        try
        {
            Start();
            var line = DateTimeOffset.Now.ToString("yyyy-MM-dd HH:mm:ss.fff zzz") + " " + message;
            lock (Gate)
            {
                if (_path is null)
                {
                    return;
                }

                File.AppendAllText(_path, line + Environment.NewLine, Encoding.UTF8);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
        }
    }

    /// <summary>Test hook to reset session state between tests.</summary>
    internal static void ResetForTests()
    {
        lock (Gate)
        {
            _path = null;
        }
    }
}
