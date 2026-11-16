using Dentrooper360SyncService.Manager.Workspace;

namespace Dentrooper360SyncService.Manager.Forms;

internal sealed class ManagerContext
{
    private readonly Action<string, bool> _report;

    public ManagerContext(
        ManagerWorkspace workspace,
        Form owner,
        Action<string, bool> report,
        Func<Task> cancelRefreshAsync)
    {
        Workspace = workspace;
        Owner = owner;
        _report = report;
        CancelRefreshAsync = cancelRefreshAsync;
    }

    public ManagerWorkspace Workspace { get; }

    public Form Owner { get; }

    public Func<Task> CancelRefreshAsync { get; }

    public Action<bool> RequestRefresh { get; set; } = static _ => { };

    public bool IsClosed => Owner.IsDisposed;

    public void Report(string message, bool error = false) => _report(message, error);

    public void Info(string message) =>
        MessageBox.Show(Owner, message, Owner.Text, MessageBoxButtons.OK, MessageBoxIcon.Information);

    public void Warn(string message) =>
        MessageBox.Show(Owner, message, Owner.Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);

    public void Error(string message) =>
        MessageBox.Show(Owner, message, Owner.Text, MessageBoxButtons.OK, MessageBoxIcon.Error);

    public bool Confirm(string message, MessageBoxDefaultButton defaultButton = MessageBoxDefaultButton.Button1) =>
        MessageBox.Show(
            Owner,
            message,
            Owner.Text,
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning,
            defaultButton) == DialogResult.Yes;
}
