using Dentrooper360SyncService.Management.Configuration.Host;
using Dentrooper360SyncService.Manager.Pages;

namespace Dentrooper360SyncService.Manager.Forms;

internal sealed class HostSummaryPresenter
{
    private readonly ManagerHeader _header;
    private readonly OverviewPage _overview;

    public HostSummaryPresenter(ManagerHeader header, OverviewPage overview)
    {
        _header = header;
        _overview = overview;
    }

    public void Apply(HostServiceConfig? host)
    {
        if (host is null)
        {
            _header.ShowMode("Not installed");
            _overview.ShowHost(null);
            return;
        }

        _header.ShowMode(host.DeploymentMode.ToString());
        _overview.ShowHost(host);
    }
}
