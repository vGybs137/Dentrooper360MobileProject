using Dentrooper360SyncService.Worker.Logging;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Dentrooper360SyncService.Tests;

public sealed class RollingFileLoggerProviderTests
{
    [Fact]
    public void Writes_log_lines_to_daily_file()
    {
        var directory = Path.Combine(Path.GetTempPath(), "Dentrooper360-Logs-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            using var provider = new RollingFileLoggerProvider(directory, filePrefix: "sync");
            var logger = provider.CreateLogger("Test.Category");
            logger.LogInformation("hello-from-file-logger");

            var files = Directory.GetFiles(directory, "sync-*.log");
            var path = Assert.Single(files);
            var text = File.ReadAllText(path);
            Assert.Contains("hello-from-file-logger", text);
            Assert.Contains("Test.Category", text);
        }
        finally
        {
            try
            {
                Directory.Delete(directory, recursive: true);
            }
            catch (IOException)
            {
            }
        }
    }
}
