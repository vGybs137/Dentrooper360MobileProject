using Dentrooper360SyncService.Management.Configuration.Host;
using Dentrooper360SyncService.Management.Configuration.Paths;
using Dentrooper360SyncService.Management.Configuration.Tenant;
using Dentrooper360SyncService.Management.Diagnostics;
using Dentrooper360SyncService.Management.Ipc;
using Dentrooper360SyncService.Management.ServiceControl;
using Dentrooper360SyncService.Manager.Forms;
using Dentrooper360SyncService.Manager.Workspace;

namespace Dentrooper360SyncService.Manager;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        var root = SyncServicePaths.DefaultRootDirectory;
        var workspace = new ManagerWorkspace(
            root,
            new HostServiceConfigStore(root),
            new TenantRegistryStore(root),
            new SyncWindowsService(),
            new InstallationDiagnostics(root),
            new ManagementIpcClient());
        Application.Run(new MainForm(workspace));
    }
}
