using WixToolset.BootstrapperApplicationApi;

namespace Dentrooper360SyncService.Wizard;

internal static class Program
{
    [STAThread]
    private static int Main()
    {
        var application = new SetupApplication();
        ManagedBootstrapperApplication.Run(application);
        return application.ExitCode;
    }
}
