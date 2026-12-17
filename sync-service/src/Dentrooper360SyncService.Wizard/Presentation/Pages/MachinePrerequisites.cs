namespace Dentrooper360SyncService.Wizard.Presentation.Pages;

internal sealed record MachinePrerequisites(bool Administrator, bool X64, string? Runtime, bool OdbcDriver)
{
    public bool Passed => Administrator && X64 && Runtime is not null && OdbcDriver;

    public string Description => $"""
        Administrator: {(Administrator ? "Yes" : "No")}
        64-bit Windows: {(X64 ? "Yes" : "No")}
        .NET 10 runtime: {(Runtime ?? "Not found")}
        {OdbcDriver18.Name}: {(OdbcDriver ? "Installed" : "Not installed")}
        {(Runtime is null ? "The .NET 10 runtime is not installed. Run Dentrooper360SyncServiceSetup.exe again so setup can install the .NET 10 desktop runtime." : "")}
        {(OdbcDriver ? "" : OdbcConnectionTestInterpreter.DriverUnavailableMessage + " Install it, then run setup again.")}
        """;

    public static MachinePrerequisites Detect()
    {
        using var identity = System.Security.Principal.WindowsIdentity.GetCurrent();
        var principal = new System.Security.Principal.WindowsPrincipal(identity);
        return new MachinePrerequisites(
            principal.IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator),
            Environment.Is64BitOperatingSystem,
            FindDotNet10Runtime(),
            OdbcDriver18.IsInstalled());
    }

    private static string? FindDotNet10Runtime()
    {
        var shared = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "dotnet", "shared", "Microsoft.NETCore.App");
        if (!Directory.Exists(shared))
        {
            return null;
        }

        return Directory.GetDirectories(shared)
            .Select(Path.GetFileName)
            .Where(name => name is not null && name.StartsWith("10.", StringComparison.Ordinal))
            .OrderDescending()
            .FirstOrDefault();
    }
}
