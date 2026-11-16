using Dentrooper360SyncService.Management.ServiceControl;
using Dentrooper360SyncService.Manager.Pages;
using Dentrooper360SyncService.Manager.Theming;

namespace Dentrooper360SyncService.Manager.Forms;

internal sealed class ServiceStatusPresenter
{
    private readonly ManagerHeader _header;
    private readonly OverviewPage _overview;
    private readonly ServicePage _service;

    public ServiceStatusPresenter(ManagerHeader header, OverviewPage overview, ServicePage service)
    {
        _header = header;
        _overview = overview;
        _service = service;
    }

    public void Bind(SyncServiceStatus status)
    {
        var text = status.State.ToString();
        _service.ShowState($"Service: {text}" +
            (string.IsNullOrWhiteSpace(status.DisplayName) ? "" : $" ({status.DisplayName})"));
        var color = status.State switch
        {
            SyncServiceState.Running => ManagerTheme.Running,
            SyncServiceState.NotInstalled or SyncServiceState.Unknown => ManagerTheme.Error,
            _ => SystemColors.ControlText,
        };
        _header.ShowState(text, color);
        _overview.ShowServiceState(text, color);
    }

    public void ShowUnavailable(string message)
    {
        _service.ShowState($"Service: error — {message}");
        _header.ShowState("Unavailable", ManagerTheme.Error);
        _overview.ShowServiceState("Unavailable", ManagerTheme.Error);
    }
}
