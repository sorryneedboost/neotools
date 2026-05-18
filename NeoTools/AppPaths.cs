namespace NeoTools;

internal sealed class AppPaths
{
    private AppPaths(string appDataRoot, string settingsPath, string logsDirectory, string toolsDirectory)
    {
        AppDataRoot = appDataRoot;
        SettingsPath = settingsPath;
        LogsDirectory = logsDirectory;
        ToolsDirectory = toolsDirectory;
    }

    public string AppDataRoot { get; }

    public string SettingsPath { get; }

    public string LogsDirectory { get; }

    public string ToolsDirectory { get; }

    public static AppPaths Create()
    {
        var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "NeoTools");
        var logs = Path.Combine(root, "Logs");
        var tools = Path.Combine(root, "Tools");

        Directory.CreateDirectory(root);
        Directory.CreateDirectory(logs);
        Directory.CreateDirectory(tools);

        return new AppPaths(root, Path.Combine(root, "settings.json"), logs, tools);
    }
}
