using Dentrooper360SyncService.Management.Configuration.Paths;
using Dentrooper360SyncService.Manager.Pages;
using Dentrooper360SyncService.Manager.Workspace;

namespace Dentrooper360SyncService.Manager.Forms;

internal sealed class ServiceCommandController
{
    private readonly ManagerContext _context;
    private readonly ServiceStatusPresenter _status;
    private readonly OverviewPage _overview;
    private readonly ServicePage _service;
    private bool _inFlight;

    public ServiceCommandController(
        ManagerContext context,
        ServiceStatusPresenter status,
        OverviewPage overview,
        ServicePage service)
    {
        _context = context;
        _status = status;
        _overview = overview;
        _service = service;
    }

    public async Task RunAsync(ServiceControlCommand command)
    {
        if (_inFlight)
        {
            return;
        }

        if (command is ServiceControlCommand.Stop or ServiceControlCommand.Restart)
        {
            var verb = command == ServiceControlCommand.Stop ? "Stop" : "Restart";
            if (!_context.Confirm(
                $"{verb} the Windows service {SyncServicePaths.WindowsServiceName}?",
                MessageBoxDefaultButton.Button2))
            {
                return;
            }
        }

        _inFlight = true;
        SetEnabled(false);
        _context.Report("Waiting for the service…");
        try
        {
            var status = (await _context.Workspace.ControlServiceAsync(command, TimeSpan.FromSeconds(30))).Status;
            if (_context.IsClosed)
            {
                return;
            }

            _status.Bind(status);
            _context.Report($"Service: {status.State}");
        }
        catch (Exception ex)
        {
            if (_context.IsClosed)
            {
                return;
            }

            _context.Report(ex.Message, error: true);
            _context.Error(ex.Message);
            try
            {
                var status = (await _context.Workspace.GetServiceStatusAsync()).Status;
                if (!_context.IsClosed)
                {
                    _status.Bind(status);
                }
            }
            catch (Exception refreshEx)
            {
                if (!_context.IsClosed)
                {
                    _status.ShowUnavailable(refreshEx.Message);
                }
            }
        }
        finally
        {
            _inFlight = false;
            if (!_context.IsClosed)
            {
                SetEnabled(true);
            }
        }
    }

    private void SetEnabled(bool enabled)
    {
        _overview.SetCommandsEnabled(enabled);
        _service.SetCommandsEnabled(enabled);
    }
}
