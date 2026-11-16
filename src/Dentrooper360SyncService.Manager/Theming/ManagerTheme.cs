namespace Dentrooper360SyncService.Manager.Theming;

internal static class ManagerTheme
{
    public const int PagePadding = 16;
    public const int LabelColumn = 160;

    public static readonly Color Running = Color.FromArgb(15, 123, 15);
    public static readonly Color Error = Color.Firebrick;
    public static readonly Font Body = new("Segoe UI", 9f);
    public static readonly Font Header = new("Segoe UI", 16f, FontStyle.Bold);
    public static readonly Font Title = new("Segoe UI", 12f, FontStyle.Bold);
    public static readonly Font Mono = new(FontFamily.GenericMonospace, 9f);

    public static Panel PageBody() => new()
    {
        Dock = DockStyle.Fill,
        Padding = new Padding(PagePadding),
    };

    public static Label PageTitle(string text) => new()
    {
        Text = text,
        Font = Title,
        AutoSize = true,
        Dock = DockStyle.Top,
        Padding = new Padding(0, 0, 0, 12),
    };

    public static Label SectionTitle(string text) => new()
    {
        Text = text,
        Font = Title,
        AutoSize = true,
        Dock = DockStyle.Top,
        Padding = new Padding(0, 4, 0, 8),
    };

    public static FlowLayoutPanel Toolbar() => new()
    {
        Dock = DockStyle.Top,
        AutoSize = true,
        AutoSizeMode = AutoSizeMode.GrowAndShrink,
        WrapContents = true,
        Padding = new Padding(0, 0, 0, 8),
    };

    public static Button Command(string text)
    {
        var button = new Button
        {
            Text = text,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Margin = new Padding(0, 0, 8, 8),
        };
        return button;
    }

    public static TableLayoutPanel FieldGrid()
    {
        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2,
        };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, LabelColumn));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        grid.HandleCreated += (_, _) => FitLabelColumn(grid);
        grid.DpiChangedAfterParent += (_, _) => FitLabelColumn(grid);
        return grid;
    }

    private static void FitLabelColumn(TableLayoutPanel grid)
    {
        var scale = grid.DeviceDpi / 96f;
        var width = (int)Math.Ceiling(LabelColumn * Math.Max(1f, scale));
        if (grid.ColumnStyles[0].Width != width)
        {
            grid.ColumnStyles[0].Width = width;
        }
    }

    public static void AddField(TableLayoutPanel grid, string label, Control editor)
    {
        var row = grid.RowCount++;
        grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        grid.Controls.Add(new Label
        {
            Text = label,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(0, 8, 8, 0),
        }, 0, row);
        editor.Margin = new Padding(0, 4, 0, 0);
        if (editor is TextBox)
        {
            editor.Dock = DockStyle.Fill;
        }

        grid.Controls.Add(editor, 1, row);
    }

    public static void Stack(Control host, params Control[] topToBottom)
    {
        for (var index = topToBottom.Length - 1; index >= 0; index--)
        {
            host.Controls.Add(topToBottom[index]);
        }
    }
}

/// <summary>
/// Applies a splitter ratio once the container has a real size. Setting the distance in the
/// initializer throws while the control is still at its default size.
/// </summary>
internal sealed class RatioSplitContainer : SplitContainer
{
    private readonly double _ratio;
    private bool _applied;
    private bool _adjusting;
    private bool _userMoved;
    private int _appliedExtent;

    public RatioSplitContainer(double ratio)
    {
        _ratio = ratio;
        Dock = DockStyle.Fill;
        SplitterMoved += (_, _) =>
        {
            if (!_adjusting)
            {
                _userMoved = true;
            }
        };
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        if (_userMoved)
        {
            return;
        }

        var extent = Orientation == Orientation.Horizontal ? Height : Width;
        var available = extent - SplitterWidth;
        if (available < 200)
        {
            return;
        }

        if (_applied && Math.Abs(extent - _appliedExtent) < 40)
        {
            return;
        }

        try
        {
            _adjusting = true;
            SplitterDistance = Math.Clamp((int)(available * _ratio), 25, available - 25);
            _applied = true;
            _appliedExtent = extent;
        }
        catch (InvalidOperationException)
        {
        }
        finally
        {
            _adjusting = false;
        }
    }
}
