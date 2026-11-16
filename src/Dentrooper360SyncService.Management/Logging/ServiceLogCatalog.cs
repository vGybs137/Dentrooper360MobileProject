using Dentrooper360SyncService.Management.Configuration.Paths;

namespace Dentrooper360SyncService.Management.Logging;

public sealed record ServiceLogFile(string Path, string Name, DateTimeOffset LastWriteTimeUtc, long Length)
{
    public override string ToString() => Name;
}

public static class ServiceLogCatalog
{
    public const int DisplayMaxBytes = 64 * 1024;

    public const int DisplayMaxLines = 2_000;

    public static IReadOnlyList<ServiceLogFile> List(string? rootDirectory = null)
    {
        var directory = SyncServicePaths.ServiceLogDirectory(
            string.IsNullOrWhiteSpace(rootDirectory) ? SyncServicePaths.DefaultRootDirectory : rootDirectory);
        if (!Directory.Exists(directory))
        {
            return [];
        }

        return Directory.GetFiles(directory, "*.log")
            .Select(path => new FileInfo(path))
            .OrderByDescending(file => file.LastWriteTimeUtc)
            .Select(file => new ServiceLogFile(
                file.FullName,
                file.Name,
                file.LastWriteTimeUtc,
                file.Length))
            .ToArray();
    }

    public static string ReadTail(string path, int maxBytes = 512_000, int maxLines = int.MaxValue)
    {
        var text = ReadTailBytes(path, maxBytes);
        return maxLines == int.MaxValue ? text : LimitLines(text, maxLines);
    }

    private static string ReadTailBytes(string path, int maxBytes)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        if (!File.Exists(path))
        {
            return string.Empty;
        }

        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        if (stream.Length == 0)
        {
            return string.Empty;
        }

        var length = (int)Math.Min(stream.Length, Math.Max(1, maxBytes));
        stream.Seek(-length, SeekOrigin.End);
        using var reader = new StreamReader(stream);
        var text = reader.ReadToEnd();
        if (stream.Length > length)
        {
            var firstBreak = text.IndexOf('\n');
            if (firstBreak >= 0 && firstBreak + 1 < text.Length)
            {
                text = text[(firstBreak + 1)..];
            }

            text = "… (truncated)" + Environment.NewLine + text;
        }

        return text;
    }

    private static string LimitLines(string text, int maxLines)
    {
        if (maxLines <= 0 || text.Length == 0)
        {
            return text;
        }

        const string truncatedPrefix = "… (truncated)";
        var hadPrefix = text.StartsWith(truncatedPrefix, StringComparison.Ordinal);
        var body = hadPrefix ? text[truncatedPrefix.Length..].TrimStart('\r', '\n') : text;
        var lines = body.Split(["\r\n", "\n"], StringSplitOptions.None);
        if (lines.Length > 0 && lines[^1].Length == 0)
        {
            lines = lines[..^1];
        }

        if (lines.Length <= maxLines)
        {
            return text;
        }

        return truncatedPrefix + Environment.NewLine + string.Join(Environment.NewLine, lines[^maxLines..]);
    }

    public static string DirectoryPath(string? rootDirectory = null) =>
        SyncServicePaths.ServiceLogDirectory(
            string.IsNullOrWhiteSpace(rootDirectory) ? SyncServicePaths.DefaultRootDirectory : rootDirectory);
}
