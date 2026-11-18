using Dentrooper360SyncService.Sync.FirstSync;
using Dentrooper360SyncService.Sync.Registry;
using Xunit;

namespace Dentrooper360SyncService.Sync.Tests;

public sealed class CoreFirstSyncStateFilesTests
{
    [Fact]
    public void MarkPending_writes_camel_case_pending_marker()
    {
        using var temp = new TempDirectory();

        CoreFirstSyncStateFiles.MarkPending(temp.Path);

        Assert.True(CoreFirstSyncStateFiles.Exists(temp.Path));
        var json = File.ReadAllText(TenantLayout.FirstSyncStatePath(temp.Path));
        using var document = System.Text.Json.JsonDocument.Parse(json);
        Assert.Equal("pending", document.RootElement.GetProperty("status").GetString());
        Assert.True(document.RootElement.TryGetProperty("updated_at", out _));
    }

    private sealed class TempDirectory : IDisposable
    {
        public string Path { get; } = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(),
            "d360-first-sync-" + Guid.NewGuid().ToString("N"));

        public TempDirectory() => Directory.CreateDirectory(Path);

        public void Dispose()
        {
            try
            {
                if (Directory.Exists(Path))
                {
                    Directory.Delete(Path, recursive: true);
                }
            }
            catch
            {
            }
        }
    }
}
