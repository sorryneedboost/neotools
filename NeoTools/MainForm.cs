namespace NeoTools;

internal sealed class MainForm : Form
{
    private readonly AppPaths _paths;
    private readonly SettingsStore _settingsStore;
    private readonly AppSettings _settings;
    private readonly StartupManager _startupManager;
    private readonly ThemeService _themeService;
    private readonly AppLogger _logger;
    private readonly Func<IWin32Window?, Task> _runReverseVideoAsync;
    private readonly Action _exitApplication;
    private readonly Icon _windowIcon = AppIconFactory.CreateWindowIcon();
    private readonly MenuStrip _menuStrip = new();
    private readonly Panel _pageHost = new();
    private readonly Button _toolsButton = new();
    private readonly Button _settingsButton = new();
    private readonly Button _aboutButton = new();
    private ToolStripMenuItem? _startWithWindowsItem;
    private ToolStripMenuItem? _minimizeOnStartupItem;
    private ToolStripMenuItem? _closeToTrayItem;
    private CheckBox? _startWithWindowsCheck;
    private CheckBox? _minimizeOnStartupCheck;
    private CheckBox? _closeToTrayCheck;
    private ThemePalette _palette;
    private string _currentPage = "Tools";
    private bool _syncingOptions;

    public MainForm(
        AppPaths paths,
        SettingsStore settingsStore,
        AppSettings settings,
        StartupManager startupManager,
        ThemeService themeService,
        AppLogger logger,
        Func<IWin32Window?, Task> runReverseVideoAsync,
        Action exitApplication)
    {
        _paths = paths;
        _settingsStore = settingsStore;
        _settings = settings;
        _startupManager = startupManager;
        _themeService = themeService;
        _logger = logger;
        _runReverseVideoAsync = runReverseVideoAsync;
        _exitApplication = exitApplication;
        _palette = ThemePalette.From(_themeService.CurrentTheme);

        Text = "NeoTools";
        StartPosition = FormStartPosition.CenterScreen;
        Size = new Size(940, 620);
        MinimumSize = new Size(760, 480);
        Icon = _windowIcon;

        BuildMenu();
        BuildLayout();
        ShowToolsPage();
        ApplyTheme();
    }

    public bool AllowClose { get; set; }

    protected override void OnActivated(EventArgs e)
    {
        base.OnActivated(e);

        var currentPalette = ThemePalette.From(_themeService.CurrentTheme);
        if (currentPalette.Theme != _palette.Theme)
        {
            _palette = currentPalette;
            ApplyTheme();
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!AllowClose && _settings.CloseToTray && e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            Hide();
            return;
        }

        base.OnFormClosing(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _windowIcon.Dispose();
        }

        base.Dispose(disposing);
    }

    private void BuildMenu()
    {
        _menuStrip.Dock = DockStyle.Top;

        var fileMenu = new ToolStripMenuItem("File");
        var reverseVideoItem = new ToolStripMenuItem("Reverse Video");
        reverseVideoItem.Click += async (_, _) => await _runReverseVideoAsync(this);
        var exitItem = new ToolStripMenuItem("Exit");
        exitItem.Click += (_, _) => _exitApplication();
        fileMenu.DropDownItems.Add(reverseVideoItem);
        fileMenu.DropDownItems.Add(new ToolStripSeparator());
        fileMenu.DropDownItems.Add(exitItem);

        var optionsMenu = new ToolStripMenuItem("Options");
        _startWithWindowsItem = new ToolStripMenuItem("Start with Windows") { CheckOnClick = true };
        _minimizeOnStartupItem = new ToolStripMenuItem("Minimize on Startup") { CheckOnClick = true };
        _closeToTrayItem = new ToolStripMenuItem("Close Button Minimizes to Tray") { CheckOnClick = true };

        _startWithWindowsItem.CheckedChanged += (_, _) => ToggleStartWithWindows(_startWithWindowsItem.Checked);
        _minimizeOnStartupItem.CheckedChanged += (_, _) => ToggleMinimizeOnStartup(_minimizeOnStartupItem.Checked);
        _closeToTrayItem.CheckedChanged += (_, _) => ToggleCloseToTray(_closeToTrayItem.Checked);

        optionsMenu.DropDownItems.Add(_startWithWindowsItem);
        optionsMenu.DropDownItems.Add(_minimizeOnStartupItem);
        optionsMenu.DropDownItems.Add(_closeToTrayItem);

        _menuStrip.Items.Add(fileMenu);
        _menuStrip.Items.Add(optionsMenu);
        Controls.Add(_menuStrip);
        MainMenuStrip = _menuStrip;
    }

    private void BuildLayout()
    {
        var shell = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(0),
            Margin = new Padding(0)
        };
        shell.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 184));
        shell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        var rail = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 6,
            ColumnCount = 1,
            Padding = new Padding(14, 22, 14, 14),
            Tag = "Raised"
        };
        rail.RowStyles.Add(new RowStyle(SizeType.Absolute, 70));
        rail.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
        rail.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
        rail.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
        rail.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        rail.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));

        var logo = new Label
        {
            AutoSize = false,
            Dock = DockStyle.Fill,
            Text = "NeoTools",
            Font = new Font(Font.FontFamily, 16, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft
        };

        ConfigureNavButton(_toolsButton, "Tools", ShowToolsPage);
        ConfigureNavButton(_settingsButton, "Settings", ShowSettingsPage);
        ConfigureNavButton(_aboutButton, "About", ShowAboutPage);

        var appDataLabel = new Label
        {
            AutoSize = false,
            Dock = DockStyle.Fill,
            Text = "AppData backed",
            TextAlign = ContentAlignment.BottomLeft,
            Tag = "Muted"
        };

        rail.Controls.Add(logo, 0, 0);
        rail.Controls.Add(_toolsButton, 0, 1);
        rail.Controls.Add(_settingsButton, 0, 2);
        rail.Controls.Add(_aboutButton, 0, 3);
        rail.Controls.Add(appDataLabel, 0, 5);

        _pageHost.Dock = DockStyle.Fill;
        _pageHost.Padding = new Padding(28, 24, 28, 28);

        shell.Controls.Add(rail, 0, 0);
        shell.Controls.Add(_pageHost, 1, 0);
        Controls.Add(shell);
        shell.BringToFront();
        _menuStrip.BringToFront();
    }

    private void ConfigureNavButton(Button button, string text, Action click)
    {
        button.Text = text;
        button.Dock = DockStyle.Fill;
        button.Margin = new Padding(0, 0, 0, 8);
        button.TextAlign = ContentAlignment.MiddleLeft;
        button.Padding = new Padding(12, 0, 0, 0);
        button.Click += (_, _) => click();
    }

    private void ShowToolsPage()
    {
        _currentPage = "Tools";
        _pageHost.Controls.Clear();
        _pageHost.Controls.Add(CreateToolsPage());
        ApplyTheme();
    }

    private void ShowSettingsPage()
    {
        _currentPage = "Settings";
        _pageHost.Controls.Clear();
        _pageHost.Controls.Add(CreateSettingsPage());
        ApplyTheme();
    }

    private void ShowAboutPage()
    {
        _currentPage = "About";
        _pageHost.Controls.Clear();
        _pageHost.Controls.Add(CreateAboutPage());
        ApplyTheme();
    }

    private Control CreateToolsPage()
    {
        var page = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3
        };
        page.RowStyles.Add(new RowStyle(SizeType.Absolute, 76));
        page.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        page.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));

        page.Controls.Add(CreatePageHeader("Tools", "Focused utilities that stay one click away from the tray."), 0, 0);

        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 2,
            Padding = new Padding(0, 10, 0, 0)
        };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 174));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        grid.Controls.Add(CreateReverseVideoCard(), 0, 0);
        page.Controls.Add(grid, 0, 1);

        var footer = new Label
        {
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Text = $"Settings and logs: {_paths.AppDataRoot}",
            AutoEllipsis = true,
            Tag = "Muted"
        };
        page.Controls.Add(footer, 0, 2);

        return page;
    }

    private Control CreateSettingsPage()
    {
        var page = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3
        };
        page.RowStyles.Add(new RowStyle(SizeType.Absolute, 76));
        page.RowStyles.Add(new RowStyle(SizeType.Absolute, 160));
        page.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        page.Controls.Add(CreatePageHeader("Settings", "Launch and tray behavior for the portable app."), 0, 0);

        var settingsPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(18),
            Height = 150,
            Tag = "Raised"
        };

        _startWithWindowsCheck = CreateOptionCheckBox("Start with Windows", _settings.StartWithWindows, ToggleStartWithWindows);
        _minimizeOnStartupCheck = CreateOptionCheckBox("Minimize on Startup", _settings.MinimizeOnStartup, ToggleMinimizeOnStartup);
        _closeToTrayCheck = CreateOptionCheckBox("Close Button Minimizes to Tray", _settings.CloseToTray, ToggleCloseToTray);

        settingsPanel.Controls.Add(_startWithWindowsCheck, 0, 0);
        settingsPanel.Controls.Add(_minimizeOnStartupCheck, 0, 1);
        settingsPanel.Controls.Add(_closeToTrayCheck, 0, 2);
        page.Controls.Add(settingsPanel, 0, 1);

        return page;
    }

    private Control CreateAboutPage()
    {
        var page = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3
        };
        page.RowStyles.Add(new RowStyle(SizeType.Absolute, 76));
        page.RowStyles.Add(new RowStyle(SizeType.Absolute, 180));
        page.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        page.Controls.Add(CreatePageHeader("About", "A portable Windows quality-of-life toolkit."), 0, 0);

        var text = new Label
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(18),
            TextAlign = ContentAlignment.TopLeft,
            Tag = "Muted",
            Text = "NeoTools runs from the tray, stores user data in AppData, and follows the current Windows app theme. The first bundled tool is Reverse Video, powered by a staged slim FFmpeg build when included in the release executable."
        };

        var panel = new Panel { Dock = DockStyle.Fill, Tag = "Raised" };
        panel.Controls.Add(text);
        page.Controls.Add(panel, 0, 1);

        return page;
    }

    private Control CreatePageHeader(string title, string subtitle)
    {
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2
        };
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));

        var titleLabel = new Label
        {
            Dock = DockStyle.Fill,
            Text = title,
            Font = new Font(Font.FontFamily, 20, FontStyle.Bold),
            TextAlign = ContentAlignment.BottomLeft
        };
        var subtitleLabel = new Label
        {
            Dock = DockStyle.Fill,
            Text = subtitle,
            TextAlign = ContentAlignment.TopLeft,
            Tag = "Muted"
        };

        panel.Controls.Add(titleLabel, 0, 0);
        panel.Controls.Add(subtitleLabel, 0, 1);
        return panel;
    }

    private Control CreateReverseVideoCard()
    {
        var card = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 18, 18),
            Padding = new Padding(18),
            ColumnCount = 1,
            RowCount = 4,
            Tag = "Raised"
        };
        card.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        card.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));
        card.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        card.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));

        var title = new Label
        {
            Dock = DockStyle.Fill,
            Text = "Reverse Video",
            Font = new Font(Font.FontFamily, 12, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft
        };
        var description = new Label
        {
            Dock = DockStyle.Fill,
            Text = "Choose a source file, verify it as video, then render a reversed timeline to a save-as path.",
            Tag = "Muted"
        };
        var button = new Button
        {
            Text = "Run",
            Dock = DockStyle.Right,
            Width = 104,
            Tag = "Primary"
        };
        button.Click += async (_, _) => await _runReverseVideoAsync(this);

        card.Controls.Add(title, 0, 0);
        card.Controls.Add(description, 0, 1);
        card.Controls.Add(new Label(), 0, 2);
        card.Controls.Add(button, 0, 3);
        return card;
    }

    private CheckBox CreateOptionCheckBox(string text, bool isChecked, Action<bool> changed)
    {
        var checkBox = new CheckBox
        {
            Dock = DockStyle.Fill,
            Text = text,
            Checked = isChecked,
            AutoSize = false,
            Height = 34
        };
        checkBox.CheckedChanged += (_, _) =>
        {
            if (!_syncingOptions)
            {
                changed(checkBox.Checked);
            }
        };

        return checkBox;
    }

    private void ToggleStartWithWindows(bool enabled)
    {
        if (_syncingOptions)
        {
            return;
        }

        try
        {
            _startupManager.SetEnabled(enabled);
            _settings.StartWithWindows = enabled;
            SaveSettingsAndSyncOptions();
        }
        catch (Exception ex)
        {
            _logger.Error("Failed to update Windows startup setting.", ex);
            ThemedPromptDialog.ShowMessage(this, _palette, "Startup setting was not changed", "NeoTools could not update the Windows startup registry entry. Check permissions for the current user account.", "OK");
            _settings.StartWithWindows = _startupManager.IsEnabledForCurrentExecutable();
            SaveSettingsAndSyncOptions();
        }
    }

    private void ToggleMinimizeOnStartup(bool enabled)
    {
        if (_syncingOptions)
        {
            return;
        }

        _settings.MinimizeOnStartup = enabled;
        SaveSettingsAndSyncOptions();
    }

    private void ToggleCloseToTray(bool enabled)
    {
        if (_syncingOptions)
        {
            return;
        }

        _settings.CloseToTray = enabled;
        SaveSettingsAndSyncOptions();
    }

    private void SaveSettingsAndSyncOptions()
    {
        _settingsStore.Save(_settings);
        SyncOptionControls();
    }

    private void SyncOptionControls()
    {
        _syncingOptions = true;
        try
        {
            if (_startWithWindowsItem is not null)
            {
                _startWithWindowsItem.Checked = _settings.StartWithWindows;
            }

            if (_minimizeOnStartupItem is not null)
            {
                _minimizeOnStartupItem.Checked = _settings.MinimizeOnStartup;
            }

            if (_closeToTrayItem is not null)
            {
                _closeToTrayItem.Checked = _settings.CloseToTray;
            }

            if (_startWithWindowsCheck is not null)
            {
                _startWithWindowsCheck.Checked = _settings.StartWithWindows;
            }

            if (_minimizeOnStartupCheck is not null)
            {
                _minimizeOnStartupCheck.Checked = _settings.MinimizeOnStartup;
            }

            if (_closeToTrayCheck is not null)
            {
                _closeToTrayCheck.Checked = _settings.CloseToTray;
            }
        }
        finally
        {
            _syncingOptions = false;
        }
    }

    private void ApplyTheme()
    {
        _palette = ThemePalette.From(_themeService.CurrentTheme);
        ThemeApplier.Apply(this, _palette);
        ThemeApplier.Apply(_menuStrip, _palette);
        ApplyNavState();
        SyncOptionControls();
    }

    private void ApplyNavState()
    {
        ApplyNavButton(_toolsButton, _currentPage == "Tools");
        ApplyNavButton(_settingsButton, _currentPage == "Settings");
        ApplyNavButton(_aboutButton, _currentPage == "About");
    }

    private void ApplyNavButton(Button button, bool selected)
    {
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 1;
        button.FlatAppearance.BorderColor = selected ? _palette.Accent : _palette.Border;
        button.BackColor = selected ? _palette.Accent : _palette.SurfaceRaised;
        button.ForeColor = selected ? _palette.AccentText : _palette.Text;
        button.UseVisualStyleBackColor = false;
    }
}
