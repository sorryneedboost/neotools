namespace NeoTools;

internal sealed class ThemedPromptDialog : Form
{
    private readonly ThemePalette _palette;
    private readonly Icon _windowIcon = AppIconFactory.CreateWindowIcon();

    private ThemedPromptDialog(ThemePalette palette, string title, string message, string primaryText, string? secondaryText)
    {
        _palette = palette;

        Text = title;
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimizeBox = false;
        MaximizeBox = false;
        ShowInTaskbar = false;
        Size = new Size(460, 230);
        Icon = _windowIcon;

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 3,
            ColumnCount = 1,
            Padding = new Padding(22)
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));

        var titleLabel = new Label
        {
            Dock = DockStyle.Fill,
            Text = title,
            Font = new Font(Font.FontFamily, 12, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft
        };

        var messageLabel = new Label
        {
            Dock = DockStyle.Fill,
            Text = message,
            Tag = "Muted"
        };

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false
        };

        var primaryButton = new Button
        {
            Text = primaryText,
            DialogResult = DialogResult.Yes,
            Width = 132,
            Height = 32,
            Tag = "Primary"
        };
        buttons.Controls.Add(primaryButton);
        AcceptButton = primaryButton;

        if (!string.IsNullOrWhiteSpace(secondaryText))
        {
            var secondaryButton = new Button
            {
                Text = secondaryText,
                DialogResult = DialogResult.No,
                Width = 112,
                Height = 32,
                Margin = new Padding(8, 0, 0, 0)
            };
            buttons.Controls.Add(secondaryButton);
            CancelButton = secondaryButton;
        }
        else
        {
            CancelButton = primaryButton;
        }

        root.Controls.Add(titleLabel, 0, 0);
        root.Controls.Add(messageLabel, 0, 1);
        root.Controls.Add(buttons, 0, 2);
        Controls.Add(root);

        ApplyTheme();
    }

    public static bool ShowChoice(IWin32Window? owner, ThemePalette palette, string title, string message, string primaryText, string secondaryText)
    {
        using var dialog = new ThemedPromptDialog(palette, title, message, primaryText, secondaryText);
        return ShowDialog(dialog, owner) == DialogResult.Yes;
    }

    public static void ShowMessage(IWin32Window? owner, ThemePalette palette, string title, string message, string primaryText)
    {
        using var dialog = new ThemedPromptDialog(palette, title, message, primaryText, null);
        ShowDialog(dialog, owner);
    }

    private static DialogResult ShowDialog(Form dialog, IWin32Window? owner)
    {
        return owner is null ? dialog.ShowDialog() : dialog.ShowDialog(owner);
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
