using Dentrooper360SyncService.Manager.Forms;

namespace Dentrooper360SyncService.Manager;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}
