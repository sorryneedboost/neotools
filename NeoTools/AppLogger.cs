namespace NeoTools;

internal sealed class AppLogger
{
    private readonly AppPaths _paths;
    private readonly object _syncRoot = new();

    public AppLogger(AppPaths paths)
    {
        _paths = paths;
    }

    public void Info(string message) => Write("INFO", message);

    public void Warn(string message) => Write("WARN", message);

    public void Error(string message, Exception? exception = null)
    {
        Write("ERROR", exception is null ? message : $"{message}{Environment.NewLine}{exception}");
    }

    private void Write(string level, string message)
    {
        try
        {
            var line = $"{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss.fff zzz} [{level}] {message}";
            var logPath = Path.Combine(_paths.LogsDirectory, $"neotools-{DateTimeOffset.Now:yyyyMMdd}.log");

            lock (_syncRoot)
            {
                File.AppendAllText(logPath, line + Environment.NewLine);
            }
        }
        catch
        {
            // Logging should never interrupt the tray app.
        }
    }
}
