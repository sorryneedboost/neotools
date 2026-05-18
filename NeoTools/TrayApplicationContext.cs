namespace NeoTools;

internal sealed class TrayApplicationContext : ApplicationContext
{
    private readonly AppPaths _paths;
    private readonly AppLogger _logger;
    private readonly SettingsStore _settingsStore;
    private readonly AppSettings _settings;
    private readonly StartupManager _startupManager;
    private readonly ThemeService _themeService = new();
    private readonly ReverseVideoWorkflow _reverseVideoWorkflow;
    private readonly Icon _trayIcon;
    private readonly NotifyIcon _notifyIcon;
    private readonly ContextMenuStrip _trayMenu;
    private MainForm? _mainForm;
    private bool _isExiting;
    private bool _reverseVideoRunning;

    public TrayApplicationContext(
        AppPaths paths,
        AppLogger logger,
        SettingsStore settingsStore,
        AppSettings settings,
        StartupManager startupManager,
        bool startHidden)
    {
        _paths = paths;
        _logger = logger;
        _settingsStore = settingsStore;
        _settings = settings;
        _startupManager = startupManager;
        _reverseVideoWorkflow = new ReverseVideoWorkflow(paths, logger, GetPalette);

        _trayMenu = BuildTrayMenu();
        _trayIcon = AppIconFactory.CreateTrayIcon();
        _notifyIcon = new NotifyIcon
        {
            Icon = _trayIcon,
            Text = "NeoTools",
            Visible = true,
            ContextMenuStrip = _trayMenu
        };
        _notifyIcon.DoubleClick += (_, _) => ShowMainWindow();

        ApplyTrayTheme();

        if (!startHidden)
        {
            ShowMainWindow();
        }
    }

    private ThemePalette GetPalette() => ThemePalette.From(_themeService.CurrentTheme);

    private ContextMenuStrip BuildTrayMenu()
    {
        var menu = new ContextMenuStrip();

        var openItem = new ToolStripMenuItem("Open");
        openItem.Click += (_, _) => ShowMainWindow();

        var reverseVideoItem = new ToolStripMenuItem("Reverse Video");
        reverseVideoItem.Click += async (_, _) => await RunReverseVideoAsync(null);

        var exitItem = new ToolStripMenuItem("Exit");
        exitItem.Click += (_, _) => ExitApplication();

        menu.Opening += (_, _) => ApplyTrayTheme();
        menu.Items.Add(openItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(reverseVideoItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(exitItem);

        return menu;
    }

    public void ShowMainWindow()
    {
        if (_mainForm is null || _mainForm.IsDisposed)
        {
            _mainForm = new MainForm(_paths, _settingsStore, _settings, _startupManager, _themeService, _logger, RunReverseVideoAsync, ExitApplication);
        }

        if (!_mainForm.Visible)
        {
            _mainForm.Show();
        }

        if (_mainForm.WindowState == FormWindowState.Minimized)
        {
            _mainForm.WindowState = FormWindowState.Normal;
        }

        _mainForm.Activate();
    }

    private async Task RunReverseVideoAsync(IWin32Window? owner)
    {
        if (_reverseVideoRunning)
        {
            return;
        }

        try
        {
            _reverseVideoRunning = true;
            await _reverseVideoWorkflow.RunAsync(owner);
        }
        finally
        {
            _reverseVideoRunning = false;
        }
    }

    private void ApplyTrayTheme()
    {
        ThemeApplier.Apply(_trayMenu, GetPalette());
    }

    private void ExitApplication()
    {
        _isExiting = true;
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _trayIcon.Dispose();
        _trayMenu.Dispose();

        if (_mainForm is not null && !_mainForm.IsDisposed)
        {
            _mainForm.AllowClose = true;
            _mainForm.Close();
        }

        ExitThread();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && !_isExiting)
        {
            _notifyIcon.Dispose();
            _trayIcon.Dispose();
            _trayMenu.Dispose();
        }

        base.Dispose(disposing);
    }
}
