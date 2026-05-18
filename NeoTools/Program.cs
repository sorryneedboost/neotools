using System.Threading;

namespace NeoTools;

internal static class Program
{
    private const string SingleInstanceName = @"Local\NeoTools.TrayShell";

    [STAThread]
    private static void Main(string[] args)
    {
        using var singleInstance = new Mutex(true, SingleInstanceName, out var createdNew);
        if (!createdNew)
        {
            return;
        }

        ApplicationConfiguration.Initialize();

        var paths = AppPaths.Create();
        var logger = new AppLogger(paths);
        var settingsStore = new SettingsStore(paths, logger);
        var settings = settingsStore.Load();
        var startupManager = new StartupManager();

        settings.StartWithWindows = startupManager.IsEnabledForCurrentExecutable();
        settingsStore.Save(settings);

        var startHidden = settings.MinimizeOnStartup || args.Any(static arg => string.Equals(arg, "--minimized", StringComparison.OrdinalIgnoreCase));
        Application.Run(new TrayApplicationContext(paths, logger, settingsStore, settings, startupManager, startHidden));
    }
}
