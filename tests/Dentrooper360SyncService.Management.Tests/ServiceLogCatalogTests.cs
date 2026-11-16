using System.Text;
using Dentrooper360SyncService.Management.Logging;
using Xunit;

namespace Dentrooper360SyncService.Management.Tests;

public sealed class ServiceLogCatalogTests
{
    [Fact]
    public void List_and_ReadTail_work_for_service_log_files()
    {
        using var temp = new TempDirectory();
        var logDirectory = Path.Combine(temp.Path, "Logs", "Service");
        Directory.CreateDirectory(logDirectory);
        var path = Path.Combine(logDirectory, "sync-20260101.log");
        File.WriteAllText(path, "line-one\nline-two\nline-three\n", Encoding.UTF8);

        var files = ServiceLogCatalog.List(temp.Path);
        var file = Assert.Single(files);
        Assert.Equal("sync-20260101.log", file.Name);

        var tail = ServiceLogCatalog.ReadTail(path, maxBytes: 1024);
        Assert.Contains("line-two", tail);
        Assert.Contains("line-three", tail);
        Assert.Equal(Path.Combine(temp.Path, "Logs", "Service"), ServiceLogCatalog.DirectoryPath(temp.Path));
    }

    [Fact]
    public void ReadTail_truncates_large_files()
    {
        using var temp = new TempDirectory();
        var logDirectory = Path.Combine(temp.Path, "Logs", "Service");
        Directory.CreateDirectory(logDirectory);
        var path = Path.Combine(logDirectory, "sync-large.log");
        var builder = new StringBuilder();
        for (var i = 0; i < 200; i++)
        {
            builder.AppendLine($"row-{i:000}-abcdefghijklmnopqrstuvwxyz");
        }

        File.WriteAllText(path, builder.ToString(), Encoding.UTF8);
        var tail = ServiceLogCatalog.ReadTail(path, maxBytes: 120);
        Assert.StartsWith("… (truncated)", tail);
        Assert.Contains("row-", tail);
    }

    [Fact]
    public void ReadTail_keeps_only_the_requested_number_of_lines()
    {
        using var temp = new TempDirectory();
        var path = Path.Combine(temp.Path, "sync-lines.log");
        var builder = new StringBuilder();
        for (var i = 0; i < 30; i++)
        {
            builder.AppendLine($"row-{i:00}");
        }

        File.WriteAllText(path, builder.ToString(), Encoding.UTF8);
        var tail = ServiceLogCatalog.ReadTail(path, maxBytes: 100_000, maxLines: 5);

        Assert.StartsWith("… (truncated)", tail);
        Assert.Contains("row-25", tail);
        Assert.Contains("row-29", tail);
        Assert.DoesNotContain("row-24", tail);
    }
}
