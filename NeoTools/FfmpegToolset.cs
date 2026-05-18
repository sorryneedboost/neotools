using System.Diagnostics;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

namespace NeoTools;

internal sealed record FfmpegToolset(string FfmpegPath, string SourceDescription);

internal static class FfmpegLocator
{
    private const string BundledResourceName = "NeoTools.Ffmpeg.WinX64.Slim.ffmpeg.exe";
    private const string BundledLicenseResourceName = "NeoTools.Ffmpeg.WinX64.Slim.LICENSE";
    private const string BundledReadmeResourceName = "NeoTools.Ffmpeg.WinX64.Slim.README";

    public static FfmpegToolset? Find(AppPaths paths, AppLogger logger)
    {
        var extracted = TryExtractBundledFfmpeg(paths, logger);
        if (extracted is not null)
        {
            return extracted;
        }

        foreach (var candidate in GetLocalCandidates())
        {
            if (File.Exists(candidate.Path))
            {
                return new FfmpegToolset(candidate.Path, candidate.Description);
            }
        }

        var fromPath = ResolveFromPath("ffmpeg.exe");
        return fromPath is null ? null : new FfmpegToolset(fromPath, "PATH fallback");
    }

    private static FfmpegToolset? TryExtractBundledFfmpeg(AppPaths paths, AppLogger logger)
    {
        try
        {
            var assembly = Assembly.GetExecutingAssembly();
            if (!assembly.GetManifestResourceNames().Contains(BundledResourceName, StringComparer.Ordinal))
            {
                return null;
            }

            using var stream = assembly.GetManifestResourceStream(BundledResourceName);
            if (stream is null)
            {
                return null;
            }

            var targetDirectory = Path.Combine(paths.ToolsDirectory, "ffmpeg", "win-x64", "slim");
            Directory.CreateDirectory(targetDirectory);
            var targetPath = Path.Combine(targetDirectory, "ffmpeg.exe");

            if (!File.Exists(targetPath) || new FileInfo(targetPath).Length != stream.Length)
            {
                using var output = File.Create(targetPath);
                stream.CopyTo(output);
            }

            ExtractOptionalResource(assembly, BundledLicenseResourceName, Path.Combine(targetDirectory, "LICENSE"));
            ExtractOptionalResource(assembly, BundledReadmeResourceName, Path.Combine(targetDirectory, "README.ffmpeg.md"));

            return new FfmpegToolset(targetPath, "bundled slim FFmpeg");
        }
        catch (Exception ex)
        {
            logger.Error("Failed to extract bundled FFmpeg.", ex);
            return null;
        }
    }

    private static void ExtractOptionalResource(Assembly assembly, string resourceName, string targetPath)
    {
        if (!assembly.GetManifestResourceNames().Contains(resourceName, StringComparer.Ordinal))
        {
            return;
        }

        using var stream = assembly.GetManifestResourceStream(resourceName);
        if (stream is null)
        {
            return;
        }

        if (File.Exists(targetPath) && new FileInfo(targetPath).Length == stream.Length)
        {
            return;
        }

        using var output = File.Create(targetPath);
        stream.CopyTo(output);
    }

    private static IEnumerable<(string Path, string Description)> GetLocalCandidates()
    {
        var baseDirectories = new[]
        {
            AppContext.BaseDirectory,
            Path.GetDirectoryName(Environment.ProcessPath) ?? AppContext.BaseDirectory
        }.Distinct(StringComparer.OrdinalIgnoreCase);

        foreach (var baseDirectory in baseDirectories)
        {
            yield return (Path.Combine(baseDirectory, "tools", "ffmpeg", "win-x64", "slim", "ffmpeg.exe"), "app-local slim FFmpeg");
            yield return (Path.Combine(baseDirectory, "tools", "ffmpeg", "ffmpeg.exe"), "app-local FFmpeg");
            yield return (Path.Combine(baseDirectory, "ffmpeg.exe"), "app-local FFmpeg");
        }
    }

    private static string? ResolveFromPath(string executableName)
    {
        var path = Environment.GetEnvironmentVariable("PATH");
        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        foreach (var directory in path.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            try
            {
                var candidate = Path.Combine(directory, executableName);
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }
            catch
            {
                // Skip malformed PATH entries.
            }
        }

        return null;
    }
}

internal sealed class FfmpegRunner
{
    private static readonly Regex FrameStatusRegex = new(@"^\s*frame=\s*\d+", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private readonly FfmpegToolset _toolset;
    private readonly AppLogger _logger;

    public FfmpegRunner(FfmpegToolset toolset, AppLogger logger)
    {
        _toolset = toolset;
        _logger = logger;
    }

    public async Task<VideoProbeResult> ProbeAsync(string sourcePath, CancellationToken cancellationToken)
    {
        if (!File.Exists(sourcePath))
        {
            return VideoProbeResult.Fail("That file no longer exists.");
        }

        try
        {
            using (File.Open(sourcePath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
            }
        }
        catch (Exception ex)
        {
            return VideoProbeResult.Fail($"NeoTools could not read that file: {ex.Message}");
        }

        var inspect = await RunProcessAsync(
            new[]
            {
                "-hide_banner",
                "-i",
                sourcePath
            },
            cancellationToken);

        var streamDescription = inspect.CombinedOutput;
        var hasVideo = streamDescription.Contains("Video:", StringComparison.OrdinalIgnoreCase);
        var hasAudio = streamDescription.Contains("Audio:", StringComparison.OrdinalIgnoreCase);
        if (!hasVideo)
        {
            return VideoProbeResult.Fail("That file does not appear to contain a video stream.");
        }

        var decode = await RunProcessAsync(
            new[]
            {
                "-v",
                "error",
                "-nostdin",
                "-i",
                sourcePath,
                "-map",
                "0:v:0",
                "-frames:v",
                "1",
                "-f",
                "null",
                "-"
            },
            cancellationToken);

        if (decode.ExitCode != 0)
        {
            var reason = string.IsNullOrWhiteSpace(decode.CombinedOutput)
                ? "FFmpeg could not decode the first video frame."
                : decode.CombinedOutput.Trim();
            return VideoProbeResult.Fail(reason);
        }

        return VideoProbeResult.Ok(hasAudio, _toolset.SourceDescription);
    }

    public async Task<RenderResult> ReverseAsync(
        string sourcePath,
        string destinationPath,
        bool includeAudio,
        IProgress<string>? progress,
        CancellationToken cancellationToken)
    {
        var arguments = new List<string>
        {
            "-hide_banner",
            "-y",
            "-nostdin",
            "-i",
            sourcePath,
            "-map",
            "0:v:0",
            "-vf",
            "reverse"
        };

        if (includeAudio)
        {
            arguments.AddRange(new[] { "-map", "0:a:0", "-af", "areverse" });
        }
        else
        {
            arguments.Add("-an");
        }

        arguments.Add(destinationPath);

        _logger.Info($"Running FFmpeg reverse render using {_toolset.SourceDescription}: {sourcePath} -> {destinationPath}");
        var result = await RunProcessAsync(arguments, cancellationToken, line =>
        {
            if (FrameStatusRegex.IsMatch(line))
            {
                progress?.Report(line.Trim());
            }
        });

        if (result.ExitCode == 0 && File.Exists(destinationPath))
        {
            return RenderResult.Ok();
        }

        var message = string.IsNullOrWhiteSpace(result.CombinedOutput)
            ? "FFmpeg did not produce an output file."
            : LastUsefulLines(result.CombinedOutput, 8);
        return RenderResult.Fail(message);
    }

    private async Task<ProcessResult> RunProcessAsync(
        IEnumerable<string> arguments,
        CancellationToken cancellationToken,
        Action<string>? onErrorLine = null)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = _toolset.FfmpegPath,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardError = true,
            RedirectStandardOutput = true,
            StandardErrorEncoding = Encoding.UTF8,
            StandardOutputEncoding = Encoding.UTF8
        };

        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        using var process = new Process { StartInfo = startInfo };
        var output = new StringBuilder();
        var error = new StringBuilder();

        try
        {
            if (!process.Start())
            {
                return new ProcessResult(-1, string.Empty, "FFmpeg could not be started.");
            }

            var outputTask = Task.Run(async () =>
            {
                while (await process.StandardOutput.ReadLineAsync(cancellationToken) is { } line)
                {
                    output.AppendLine(line);
                }
            }, cancellationToken);

            var errorTask = Task.Run(async () =>
            {
                while (await process.StandardError.ReadLineAsync(cancellationToken) is { } line)
                {
                    error.AppendLine(line);
                    onErrorLine?.Invoke(line);
                }
            }, cancellationToken);

            await process.WaitForExitAsync(cancellationToken);
            await Task.WhenAll(outputTask, errorTask);

            return new ProcessResult(process.ExitCode, output.ToString(), error.ToString());
        }
        catch (OperationCanceledException)
        {
            TryKill(process);
            throw;
        }
        catch (Exception ex)
        {
            _logger.Error("FFmpeg process failed.", ex);
            return new ProcessResult(-1, output.ToString(), ex.Message);
        }
    }

    private static void TryKill(Process process)
    {
        try
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
        }
        catch
        {
            // Best-effort cleanup after user cancellation.
        }
    }

    private static string LastUsefulLines(string text, int count)
    {
        var lines = text.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return string.Join(Environment.NewLine, lines.TakeLast(count));
    }

    private sealed record ProcessResult(int ExitCode, string StandardOutput, string StandardError)
    {
        public string CombinedOutput => $"{StandardOutput}{Environment.NewLine}{StandardError}".Trim();
    }
}

internal sealed record VideoProbeResult(bool Success, bool HasAudio, string? EngineDescription, string? Error)
{
    public static VideoProbeResult Ok(bool hasAudio, string engineDescription) => new(true, hasAudio, engineDescription, null);

    public static VideoProbeResult Fail(string error) => new(false, false, null, error);
}

internal sealed record RenderResult(bool Success, string? Error)
{
    public static RenderResult Ok() => new(true, null);

    public static RenderResult Fail(string error) => new(false, error);
}
