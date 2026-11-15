using System.ServiceProcess;

namespace Dentrooper360SyncService.Wizard.Maintenance;

internal static class WindowsServiceLifecycle
{
    public static bool TryStop(Action<string>? log = null, TimeSpan? timeout = null)
    {
        try
        {
            using var controller = new ServiceController(CoreSql.WindowsServiceName);
            _ = controller.Status;
            if (controller.Status == ServiceControllerStatus.Stopped)
            {
                return true;
            }

            if (controller.Status is ServiceControllerStatus.StopPending)
            {
                controller.WaitForStatus(ServiceControllerStatus.Stopped, timeout ?? TimeSpan.FromSeconds(30));
                return true;
            }

            controller.Stop();
            controller.WaitForStatus(ServiceControllerStatus.Stopped, timeout ?? TimeSpan.FromSeconds(30));
            return true;
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception or System.TimeoutException)
        {
            log?.Invoke($"The Windows service could not be stopped before SQL login cleanup. {ex.Message}");
            return false;
        }
    }

    public static bool TryStart(Action<string>? log = null, TimeSpan? timeout = null)
    {
        try
        {
            using var controller = new ServiceController(CoreSql.WindowsServiceName);
            _ = controller.Status;
            if (controller.Status == ServiceControllerStatus.Running)
            {
                return true;
            }

            controller.Start();
            controller.WaitForStatus(ServiceControllerStatus.Running, timeout ?? TimeSpan.FromSeconds(30));
            return true;
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception or System.TimeoutException)
        {
            log?.Invoke($"The Windows service could not be restarted after SQL login cleanup. {ex.Message}");
            return false;
        }
    }
}
