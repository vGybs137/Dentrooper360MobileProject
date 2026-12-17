namespace Dentrooper360SyncService.Wizard.Presentation.Forms;

internal static class WizardNavigation
{
    public static void ShowPage(Panel[] pages, Panel overlayHost, int index)
    {
        overlayHost.Visible = false;
        for (var i = 0; i < pages.Length; i++)
        {
            pages[i].Visible = i == index;
        }
    }

    public static void ShowOverlay(Panel[] pages, Panel overlayHost, Control body)
    {
        foreach (var page in pages)
        {
            page.Visible = false;
        }

        overlayHost.Controls.Clear();
        body.Dock = DockStyle.Fill;
        overlayHost.Controls.Add(body);
        overlayHost.Visible = true;
        overlayHost.BringToFront();
    }

    public static void Refresh(
        int page,
        int pageCount,
        bool overlay,
        bool installing,
        bool busy,
        bool browsing,
        bool detectionComplete,
        bool sqlReady,
        bool prerequisitesPassed,
        bool canTest,
        bool databaseReady,
        string readyVerb,
        Button back,
        Button next,
        Button cancel,
        DatabasePage database)
    {
        back.Enabled = !overlay && page > 0 && page < WizardPages.Install && !installing && !busy;
        next.Visible = !overlay && page < WizardPages.Install;
        next.Text = page == WizardPages.Ready ? readyVerb : "Next";
        cancel.Text = page == pageCount - 1 ? "Close" : "Cancel";
        next.Enabled = detectionComplete
            && !busy
            && canTest
            && databaseReady
            && (page != WizardPages.Prerequisites || prerequisitesPassed)
            && (page != WizardPages.Provision || sqlReady);
        var idle = canTest && !busy && !installing && !browsing;
        database.TestConnection.Enabled = idle;
        database.BrowseServers.Enabled = idle;
        database.BrowseDatabases.Enabled = idle;
        cancel.Enabled = !installing && !busy;
    }
}
