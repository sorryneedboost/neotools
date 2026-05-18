namespace NeoTools;

internal sealed class ProgressDialog : Form
{
    private readonly Icon _windowIcon = AppIconFactory.CreateWindowIcon();
    private readonly Label _statusLabel = new();
    private readonly ProgressBar _progressBar = new();
    private readonly Button _cancelButton = new();
    private readonly ThemePalette _palette;

    public ProgressDialog(ThemePalette palette, string title, string status)
    {
        _palette = palette;

        Text = title;
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimizeBox = false;
        MaximizeBox = false;
        ShowInTaskbar = false;
        Size = new Size(520, 190);
        Icon = _windowIcon;

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(22)
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));

        _statusLabel.Dock = DockStyle.Fill;
        _statusLabel.Text = status;
        _statusLabel.TextAlign = ContentAlignment.MiddleLeft;

        _progressBar.Dock = DockStyle.Fill;
        _progressBar.Style = ProgressBarStyle.Marquee;
        _progressBar.MarqueeAnimationSpeed = 30;

        var buttonPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false
        };

        _cancelButton.Text = "Cancel";
        _cancelButton.Width = 112;
        _cancelButton.Height = 32;
        _cancelButton.Click += (_, _) =>
        {
            CancelRequested?.Invoke(this, EventArgs.Empty);
            _cancelButton.Enabled = false;
            SetStatus("Cancelling...");
        };
        buttonPanel.Controls.Add(_cancelButton);

        root.Controls.Add(_statusLabel, 0, 0);
        root.Controls.Add(_progressBar, 0, 1);
        root.Controls.Add(buttonPanel, 0, 2);
        Controls.Add(root);

        ApplyTheme();
    }

    public event EventHandler? CancelRequested;

    public void SetStatus(string status)
    {
        if (IsDisposed)
        {
            return;
        }

        if (InvokeRequired)
        {
            BeginInvoke(() => SetStatus(status));
            return;
        }

        _statusLabel.Text = status;
    }

    private void ApplyTheme()
    {
        ThemeApplier.Apply(this, _palette);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _windowIcon.Dispose();
        }

        base.Dispose(disposing);
    }
}
