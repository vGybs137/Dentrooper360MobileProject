using System.Text;
using Dentrooper360SyncService.Management.Configuration.Host;
using Dentrooper360SyncService.Management.Configuration.Paths;
using Dentrooper360SyncService.Management.Configuration.Security;
using Dentrooper360SyncService.Management.Configuration.Tenant;
using Dentrooper360SyncService.Management.ServiceControl;

namespace Dentrooper360SyncService.Management.Diagnostics;

public sealed record DiagnosticCheck(string Name, bool Passed, string Detail);

public sealed class DiagnosticReport
{
    public required string RootDirectory { get; init; }

    public required IReadOnlyList<DiagnosticCheck> Checks { get; init; }

    public bool AllCriticalPassed => Checks.Where(IsCritical).All(check => check.Passed);

    public string Format()
    {
        var builder = new StringBuilder();
        builder.AppendLine($"Root: {RootDirectory}");
        foreach (var check in Checks)
        {
            builder.Append(check.Passed ? "[OK]  " : "[!!] ");
            builder.Append(check.Name);
            if (!string.IsNullOrWhiteSpace(check.Detail))
            {
                builder.Append(" — ");
                builder.Append(check.Detail);
            }

            builder.AppendLine();
        }

        return builder.ToString();
    }

    private static bool IsCritical(DiagnosticCheck check) =>
        check.Name is "Root directory" or "service-config.json" or "Deployment mode";
}

public sealed class InstallationDiagnostics
{
    private readonly string _rootDirectory;
    private readonly string _serviceName;

    public InstallationDiagnostics(
        string? rootDirectory = null,
        string serviceName = SyncServicePaths.WindowsServiceName)
    {
        _rootDirectory = string.IsNullOrWhiteSpace(rootDirectory)
            ? SyncServicePaths.DefaultRootDirectory
            : rootDirectory;
        _serviceName = serviceName;
    }

    public DiagnosticReport Inspect(SyncServiceStatus? serviceStatus = null)
    {
        var checks = new List<DiagnosticCheck>();
        var rootExists = Directory.Exists(_rootDirectory);
        checks.Add(new DiagnosticCheck(
            "Root directory",
            rootExists,
            rootExists ? _rootDirectory : "Missing"));

        var configPath = SyncServicePaths.ServiceConfigPath(_rootDirectory);
        var configExists = File.Exists(configPath);
        checks.Add(new DiagnosticCheck("service-config.json", configExists, configPath));

        HostServiceConfig? host = null;
        if (configExists)
        {
            try
            {
                host = new HostServiceConfigStore(_rootDirectory, _serviceName).TryRead();
                checks.Add(new DiagnosticCheck(
                    "Deployment mode",
                    host is not null,
                    host?.DeploymentMode.ToString() ?? "Unreadable"));
            }
            catch (Exception ex)
            {
                checks.Add(new DiagnosticCheck("Deployment mode", false, ex.Message));
            }
        }

        if (host is not null)
        {
            checks.Add(new DiagnosticCheck(
                "Host SQL secret",
                host.DeploymentMode != HostDeploymentMode.OnPremise || host.RuntimeSqlSecretPresent,
                host.RuntimeSqlSecretPresent ? "Present" : "Missing"));
            checks.Add(new DiagnosticCheck(
                "Host clinic API secret",
                true,
                host.ClinicApiSecretPresent ? "Present" : "Not present"));
            checks.Add(new DiagnosticCheck(
                "Max concurrent tenants",
                true,
                host.MaxConcurrentTenants?.ToString() ?? "(default)"));
        }

        if (host?.DeploymentMode == HostDeploymentMode.Cloud || File.Exists(SyncServicePaths.TenantsIndexPath(_rootDirectory)))
        {
            var indexExists = File.Exists(SyncServicePaths.TenantsIndexPath(_rootDirectory));
            checks.Add(new DiagnosticCheck(
                "tenants.json",
                indexExists,
                SyncServicePaths.TenantsIndexPath(_rootDirectory)));

            if (indexExists)
            {
                var tenants = new TenantRegistryStore(_rootDirectory, _serviceName).List();
                checks.Add(new DiagnosticCheck(
                    "Registered tenants",
                    true,
                    $"{tenants.Count} ({tenants.Count(t => t.Index.Enabled)} enabled)"));

                foreach (var tenant in tenants)
                {
                    var ready = tenant.RuntimeSqlSecretPresent
                        && tenant.ClinicApiSecretPresent
                        && !string.IsNullOrWhiteSpace(tenant.Config.Server)
                        && !string.IsNullOrWhiteSpace(tenant.Config.Database)
                        && !string.IsNullOrWhiteSpace(tenant.Config.RuntimeSqlLogin)
                        && !string.IsNullOrWhiteSpace(tenant.Config.ClinicApiUrl);
                    checks.Add(new DiagnosticCheck(
                        $"Tenant {tenant.Index.CustomerId}",
                        ready,
                        ready
                            ? $"enabled={tenant.Index.Enabled}"
                            : "Incomplete config or secrets"));
                }
            }
        }

        var logDirectory = SyncServicePaths.ServiceLogDirectory(_rootDirectory);
        checks.Add(new DiagnosticCheck(
            "Service log directory",
            Directory.Exists(logDirectory),
            logDirectory));

        if (rootExists)
        {
            checks.Add(new DiagnosticCheck(
                "Root ACL",
                ProgramDataAcl.IsRestricted(_rootDirectory, isDirectory: true, _serviceName),
                ProgramDataAcl.IsRestricted(_rootDirectory, isDirectory: true, _serviceName)
                    ? "Restricted"
                    : "Not restricted to Admins/SYSTEM/service"));
        }

        if (configExists)
        {
            checks.Add(new DiagnosticCheck(
                "Config ACL",
                ProgramDataAcl.IsRestricted(configPath, isDirectory: false, _serviceName),
                configPath));
        }

        var status = serviceStatus ?? new SyncWindowsService(_serviceName).GetStatus();
        checks.Add(new DiagnosticCheck(
            "Windows service",
            status.State != SyncServiceState.NotInstalled,
            $"{status.State}" + (status.Message is null ? "" : $" ({status.Message})")));

        return new DiagnosticReport
        {
            RootDirectory = _rootDirectory,
            Checks = checks,
        };
    }
}
