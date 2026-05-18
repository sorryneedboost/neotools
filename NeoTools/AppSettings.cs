using System.Text.Json;

namespace NeoTools;

internal sealed class AppSettings
{
    public bool StartWithWindows { get; set; }

    public bool MinimizeOnStartup { get; set; }

    public bool CloseToTray { get; set; } = true;
}

internal sealed class SettingsStore
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true
    };

    private readonly AppPaths _paths;
    private readonly AppLogger _logger;

    public SettingsStore(AppPaths paths, AppLogger logger)
    {
        _paths = paths;
        _logger = logger;
    }

    public AppSettings Load()
    {
        try
        {
            if (!File.Exists(_paths.SettingsPath))
            {
                return new AppSettings();
            }

            var json = File.ReadAllText(_paths.SettingsPath);
            return JsonSerializer.Deserialize<AppSettings>(json, SerializerOptions) ?? new AppSettings();
        }
        catch (Exception ex)
        {
            _logger.Error("Failed to load settings. Defaults will be used.", ex);
            return new AppSettings();
        }
    }

    public void Save(AppSettings settings)
    {
        try
        {
            var json = JsonSerializer.Serialize(settings, SerializerOptions);
            File.WriteAllText(_paths.SettingsPath, json);
        }
        catch (Exception ex)
        {
            _logger.Error("Failed to save settings.", ex);
        }
    }
}
