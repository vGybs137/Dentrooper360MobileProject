using System.ServiceProcess;
using Dentrooper360SyncService.Management.Configuration.Paths;

namespace Dentrooper360SyncService.Management.ServiceControl;

public enum SyncServiceState
{
    NotInstalled,
    Stopped,
    StartPending,
    StopPending,
    Running,
    ContinuePending,
    PausePending,
    Paused,
    Unknown,
}

public sealed record SyncServiceStatus(
    string ServiceName,
    SyncServiceState State,
    bool CanStart,
    bool CanStop,
    string? DisplayName,
    string? Message);

public sealed class SyncWindowsService
{
    private readonly string _serviceName;

    public SyncWindowsService(string serviceName = SyncServicePaths.WindowsServiceName)
    {
        _serviceName = string.IsNullOrWhiteSpace(serviceName)
            ? SyncServicePaths.WindowsServiceName
            : serviceName;
    }

    public SyncServiceStatus GetStatus()
    {
        try
        {
            using var controller = new ServiceController(_serviceName);
            _ = controller.Status;
            return new SyncServiceStatus(
                _serviceName,
                Map(controller.Status),
                CanStart(controller.Status),
                CanStop(controller.Status),
                controller.DisplayName,
                null);
        }
        catch (InvalidOperationException ex)
        {
            return new SyncServiceStatus(
                _serviceName,
                SyncServiceState.NotInstalled,
                CanStart: false,
                CanStop: false,
                DisplayName: null,
                Message: ex.Message);
        }
    }

    public SyncServiceStatus Start(TimeSpan? timeout = null)
    {
        using var controller = Open();
        if (controller.Status == ServiceControllerStatus.Running)
        {
            return Snapshot(controller);
        }

        controller.Start();
        controller.WaitForStatus(ServiceControllerStatus.Running, timeout ?? TimeSpan.FromSeconds(30));
        controller.Refresh();
        return Snapshot(controller);
    }

    public SyncServiceStatus Stop(TimeSpan? timeout = null)
    {
        using var controller = Open();
        if (controller.Status == ServiceControllerStatus.Stopped)
        {
            return Snapshot(controller);
        }

        controller.Stop();
        controller.WaitForStatus(ServiceControllerStatus.Stopped, timeout ?? TimeSpan.FromSeconds(30));
        controller.Refresh();
        return Snapshot(controller);
    }

    public SyncServiceStatus Restart(TimeSpan? timeout = null)
    {
        var wait = timeout ?? TimeSpan.FromSeconds(30);
        using var controller = Open();
        if (controller.Status != ServiceControllerStatus.Stopped)
        {
            controller.Stop();
            controller.WaitForStatus(ServiceControllerStatus.Stopped, wait);
        }

        controller.Start();
        controller.WaitForStatus(ServiceControllerStatus.Running, wait);
        controller.Refresh();
        return Snapshot(controller);
    }

    private ServiceController Open()
    {
        var controller = new ServiceController(_serviceName);
        try
        {
            _ = controller.Status;
            return controller;
        }
        catch
        {
            controller.Dispose();
            throw;
        }
    }

    private SyncServiceStatus Snapshot(ServiceController controller) =>
        new(
            _serviceName,
            Map(controller.Status),
            CanStart(controller.Status),
            CanStop(controller.Status),
            controller.DisplayName,
            null);

    private static bool CanStart(ServiceControllerStatus status) =>
        status is ServiceControllerStatus.Stopped or ServiceControllerStatus.Paused;

    private static bool CanStop(ServiceControllerStatus status) =>
        status is ServiceControllerStatus.Running or ServiceControllerStatus.Paused;

    private static SyncServiceState Map(ServiceControllerStatus status) => status switch
    {
        ServiceControllerStatus.Stopped => SyncServiceState.Stopped,
        ServiceControllerStatus.StartPending => SyncServiceState.StartPending,
        ServiceControllerStatus.StopPending => SyncServiceState.StopPending,
        ServiceControllerStatus.Running => SyncServiceState.Running,
        ServiceControllerStatus.ContinuePending => SyncServiceState.ContinuePending,
        ServiceControllerStatus.PausePending => SyncServiceState.PausePending,
        ServiceControllerStatus.Paused => SyncServiceState.Paused,
        _ => SyncServiceState.Unknown,
    };
}
