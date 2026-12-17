using System.Security.AccessControl;
using System.Security.Principal;

namespace Dentrooper360SyncService.Wizard.Validation.Inspection;

internal static class ServiceImagePath
{
    public static string? ExtractExecutable(string imagePath)
    {
        var trimmed = imagePath.Trim();
        if (trimmed.Length == 0)
        {
            return null;
        }

        if (trimmed.StartsWith('"'))
        {
            var end = trimmed.IndexOf('"', 1);
            return end > 1 ? trimmed[1..end] : null;
        }

        var space = trimmed.IndexOf(' ');
        return space < 0 ? trimmed : trimmed[..space];
    }

    public static bool MatchesInstalledExecutable(string imagePath, string installFolder)
    {
        var executable = ExtractExecutable(imagePath);
        if (string.IsNullOrWhiteSpace(executable))
        {
            return false;
        }

        var expected = Path.Combine(installFolder, "Dentrooper360SyncService.exe");
        return string.Equals(Path.GetFullPath(executable), Path.GetFullPath(expected), StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsUnderInstallFolder(string processImage, string installFolder)
    {
        var image = Path.GetFullPath(processImage);
        var root = Path.GetFullPath(installFolder);
        if (!root.EndsWith(Path.DirectorySeparatorChar))
        {
            root += Path.DirectorySeparatorChar;
        }

        return image.StartsWith(root, StringComparison.OrdinalIgnoreCase);
    }
}
