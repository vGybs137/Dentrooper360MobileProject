using System.Runtime.InteropServices;
using System.Security.AccessControl;
using Microsoft.Win32;

namespace Dentrooper360SyncService.Wizard.Validation.Inspection;

internal sealed class WindowsInstallationInspection(bool verifyRuntimeSql = true) : IInstallationInspection
{
    private static readonly TimeSpan ServiceRunningTimeout = TimeSpan.FromSeconds(30);

    public InstallationFacts Inspect(SetupRequest request)
    {
        RuntimeConfigStore.EnsureServiceAccess();
        var installFolder = request.InstallFolder;
        var registration = ServiceRegistration.Read();
        var running = registration is not null && ServiceRegistration.WaitForRunning(ServiceRunningTimeout);
        var processImage = running ? ServiceRegistration.QueryProcessImagePath() : null;
        var runtimeSql = verifyRuntimeSql ? CoreSql.RevalidateInstalledRuntime(request) : CoreSqlResult.Ok();
        return new InstallationFacts
        {
            ExecutableExists = File.Exists(Path.Combine(installFolder, "Dentrooper360SyncService.exe")),
            AppSettingsExists = File.Exists(Path.Combine(installFolder, "appsettings.json")),
            DevelopmentSettingsExist = File.Exists(Path.Combine(installFolder, "appsettings.Development.json")),
            ConfigExists = File.Exists(Path.Combine(CoreSql.ConfigDirectory, "service-config.json")),
            SecretExists = File.Exists(Path.Combine(CoreSql.ConfigDirectory, "runtime-sql-secret.bin")),
            ConfigAclRestricted = AccessRestricted(CoreSql.ConfigDirectory, directory: true)
                && AccessRestricted(Path.Combine(CoreSql.ConfigDirectory, "service-config.json"), directory: false),
            SecretAclRestricted = AccessRestricted(Path.Combine(CoreSql.ConfigDirectory, "runtime-sql-secret.bin"), directory: false),
            LogDirectoryExists = Directory.Exists(CoreSql.LogDirectory),
            DotNet10Present = DotNetRuntime.IsVersion10Installed(),
            ServiceRegistered = registration is not null,
            BinaryPathMatches = registration is not null && ServiceImagePath.MatchesInstalledExecutable(registration.ImagePath, installFolder),
            DelayedAutoStart = registration is { AutomaticStart: true, DelayedAutoStart: true },
            UsesVirtualAccount = registration is not null
                && string.Equals(registration.Account, CoreSql.WindowsServiceAccount, StringComparison.OrdinalIgnoreCase),
            Running = running,
            ProcessImageUnderInstallFolder = processImage is not null && ServiceImagePath.IsUnderInstallFolder(processImage, installFolder),
            RuntimeSqlVerified = runtimeSql.Succeeded,
            RuntimeSqlMessage = runtimeSql.Succeeded ? "" : InstallationText.WithoutSecrets(runtimeSql.Message, request.RuntimeSqlLogin, request.ProvisioningPassword),
        };
    }

    private static bool AccessRestricted(string path, bool directory)
    {
        if (directory ? !Directory.Exists(path) : !File.Exists(path))
        {
            return false;
        }

        FileSystemSecurity security = directory
            ? new DirectoryInfo(path).GetAccessControl()
            : new FileInfo(path).GetAccessControl();
        var rules = security.GetAccessRules(true, false, typeof(System.Security.Principal.SecurityIdentifier))
            .Cast<FileSystemAccessRule>()
            .ToArray();
        return ConfigAcl.IsServiceRestricted(rules, security.AreAccessRulesProtected);
    }
}

internal static class DotNetRuntime
{
    public static bool IsVersion10Installed()
    {
        var shared = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "dotnet", "shared", "Microsoft.NETCore.App");
        if (!Directory.Exists(shared))
        {
            return false;
        }

        return Directory.GetDirectories(shared)
            .Select(Path.GetFileName)
            .Any(name => name is not null && name.StartsWith("10.", StringComparison.Ordinal));
    }
}

internal sealed record ServiceRegistrationSnapshot(string ImagePath, string Account, bool AutomaticStart, bool DelayedAutoStart);

internal static class ServiceRegistration
{
    private const string ServiceName = "Dentrooper360SyncService";
    private const string ServiceKey = @"SYSTEM\CurrentControlSet\Services\Dentrooper360SyncService";

    public static ServiceRegistrationSnapshot? Read()
    {
        using var key = Registry.LocalMachine.OpenSubKey(ServiceKey);
        if (key is null)
        {
            return null;
        }

        var imagePath = key.GetValue("ImagePath") as string ?? "";
        var account = key.GetValue("ObjectName") as string ?? "";
        var automatic = key.GetValue("Start") is int start && start == 2;
        var delayed = key.GetValue("DelayedAutoStart") is int delayedAutoStart && delayedAutoStart == 1;
        return new ServiceRegistrationSnapshot(imagePath, account, automatic, delayed);
    }

    public static string? InstalledFolder()
    {
        var executable = Read() is { } registration ? ServiceImagePath.ExtractExecutable(registration.ImagePath) : null;
        return string.IsNullOrWhiteSpace(executable) ? null : Path.GetDirectoryName(executable);
    }

    public static bool WaitForRunning(TimeSpan timeout)
    {
        var deadline = Environment.TickCount64 + (long)timeout.TotalMilliseconds;
        do
        {
            if (QueryStatus() is { Running: true })
            {
                return true;
            }

            Thread.Sleep(500);
        }
        while (Environment.TickCount64 < deadline);

        return QueryStatus() is { Running: true };
    }

    public static string? QueryProcessImagePath()
    {
        var status = QueryStatus();
        if (status is not { Running: true, ProcessId: > 0 } running)
        {
            return null;
        }

        try
        {
            using var process = System.Diagnostics.Process.GetProcessById(running.ProcessId);
            return process.MainModule?.FileName;
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            return null;
        }
    }

    private static ServiceStatus? QueryStatus()
    {
        var manager = OpenSCManager(null, null, ScManagerConnect);
        if (manager == IntPtr.Zero)
        {
            return null;
        }

        var service = IntPtr.Zero;
        try
        {
            service = OpenService(manager, ServiceName, ServiceQueryStatus);
            if (service == IntPtr.Zero)
            {
                return null;
            }

            var status = new ServiceStatusProcess();
            if (!QueryServiceStatusEx(service, ScStatusProcessInfo, ref status, Marshal.SizeOf<ServiceStatusProcess>(), out _))
            {
                return null;
            }

            return new ServiceStatus(status.CurrentState == ServiceRunning, status.ProcessId);
        }
        finally
        {
            if (service != IntPtr.Zero)
            {
                CloseServiceHandle(service);
            }

            CloseServiceHandle(manager);
        }
    }

    private const int ScManagerConnect = 0x0001;
    private const int ServiceQueryStatus = 0x0004;
    private const int ScStatusProcessInfo = 0;
    private const int ServiceRunning = 4;

    private readonly record struct ServiceStatus(bool Running, int ProcessId);

    [StructLayout(LayoutKind.Sequential)]
    private struct ServiceStatusProcess
    {
        public int ServiceType;
        public int CurrentState;
        public int ControlsAccepted;
        public int Win32ExitCode;
        public int ServiceSpecificExitCode;
        public int CheckPoint;
        public int WaitHint;
        public int ProcessId;
        public int ServiceFlags;
    }

    [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern IntPtr OpenSCManager(string? machineName, string? databaseName, int desiredAccess);

    [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern IntPtr OpenService(IntPtr database, string serviceName, int desiredAccess);

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool QueryServiceStatusEx(
        IntPtr service,
        int infoLevel,
        ref ServiceStatusProcess buffer,
        int bufferSize,
        out int bytesNeeded);

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool CloseServiceHandle(IntPtr handle);
}
