namespace Dentrooper360SyncService.Manager.Theming;

/// <summary>
/// Stacks content from the top and scrolls when it no longer fits. Docked children are not
/// included in a panel's scroll extent, so the content is positioned explicitly.
/// </summary>
internal sealed class ScrollablePage : Panel
{
    private readonly Panel _content = new() { Location = Point.Empty };
    private int _layout;

    public ScrollablePage()
    {
        Dock = DockStyle.Fill;
        AutoScroll = true;
        Padding = new Padding(ManagerTheme.PagePadding);
        Controls.Add(_content);
    }

    public void Add(Control control)
    {
        control.Dock = DockStyle.None;
        control.Anchor = AnchorStyles.Left | AnchorStyles.Top;
        control.Margin = Padding.Empty;
        _content.Controls.Add(control);
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        if (_layout > 2)
        {
            return;
        }

        _layout++;
        try
        {
            var width = Math.Max(0, ClientSize.Width - Padding.Horizontal);
            _content.Location = new Point(Padding.Left, Padding.Top);
            var y = 0;
            foreach (Control child in _content.Controls)
            {
                child.Location = new Point(0, y);
                child.Width = width;
                child.PerformLayout();
                var preferred = Math.Max(
                    child.GetPreferredSize(new Size(width, int.MaxValue)).Height,
                    child.PreferredSize.Height);
                child.Height = Math.Max(preferred, 1);
                y += child.Height;
            }

            _content.Size = new Size(width, y);
            AutoScrollMinSize = new Size(0, y + Padding.Vertical);
        }
        finally
        {
            _layout--;
        }

        base.OnLayout(e);
    }
}