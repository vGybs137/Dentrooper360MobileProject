using Dentrooper360SyncService.Wizard;
using Xunit;

namespace Dentrooper360SyncService.Wizard.Tests;

[Trait("Category", "Unit")]
public sealed class InstallerFileLogTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("d360-setup-log-").FullName;
    private readonly string _previousDirectory;

    public InstallerFileLogTests()
    {
        _previousDirectory = InstallerFileLog.DirectoryPath;
        InstallerFileLog.ResetForTests();
        InstallerFileLog.DirectoryPath = _directory;
    }

    public void Dispose()
    {
        InstallerFileLog.ResetForTests();
        InstallerFileLog.DirectoryPath = _previousDirectory;
        Directory.Delete(_directory, recursive: true);
    }

    [Fact]
    public void Write_creates_a_setup_log_file_under_the_installer_logs_directory()
    {
        InstallerFileLog.Start("unit test");
        InstallerFileLog.Write("SQL login cleanup failed (15434).");

        var path = InstallerFileLog.CurrentPath;
        Assert.NotNull(path);
        Assert.StartsWith(_directory, path, StringComparison.OrdinalIgnoreCase);
        Assert.True(File.Exists(path));
        var text = File.ReadAllText(path);
        Assert.Contains("Setup log started", text, StringComparison.Ordinal);
        Assert.Contains("SQL login cleanup failed (15434).", text, StringComparison.Ordinal);
    }
}
