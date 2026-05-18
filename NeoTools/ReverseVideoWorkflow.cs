namespace NeoTools;

internal sealed class ReverseVideoWorkflow
{
    private readonly AppPaths _paths;
    private readonly AppLogger _logger;
    private readonly Func<ThemePalette> _paletteProvider;

    public ReverseVideoWorkflow(AppPaths paths, AppLogger logger, Func<ThemePalette> paletteProvider)
    {
        _paths = paths;
        _logger = logger;
        _paletteProvider = paletteProvider;
    }

    public async Task RunAsync(IWin32Window? owner)
    {
        var toolset = FfmpegLocator.Find(_paths, _logger);
        if (toolset is null)
        {
            ThemedPromptDialog.ShowMessage(
                owner,
                _paletteProvider(),
                "FFmpeg is not available",
                "NeoTools could not find a staged slim FFmpeg binary. Place ffmpeg.exe under tools\\ffmpeg\\win-x64\\slim beside the app or publish with the bundled resource.",
                "OK");
            return;
        }

        var runner = new FfmpegRunner(toolset, _logger);
        var source = await ChooseUsableSourceAsync(owner, runner);
        if (source is null)
        {
            return;
        }

        var destination = ChooseWritableDestination(owner, source.Value.Path);
        if (destination is null)
        {
            return;
        }

        await RenderAsync(owner, runner, source.Value.Path, destination, source.Value.HasAudio);
    }

    private async Task<ChosenSource?> ChooseUsableSourceAsync(IWin32Window? owner, FfmpegRunner runner)
    {
        while (true)
        {
            using var dialog = new OpenFileDialog
            {
                Title = "Choose a source video",
                Filter = "All files (*.*)|*.*",
                CheckFileExists = true,
                Multiselect = false,
                AutoUpgradeEnabled = true
            };

            if (ShowDialog(dialog, owner) != DialogResult.OK)
            {
                return null;
            }

            VideoProbeResult probe;
            try
            {
                probe = await runner.ProbeAsync(dialog.FileName, CancellationToken.None);
            }
            catch (OperationCanceledException)
            {
                return null;
            }

            if (probe.Success)
            {
                _logger.Info($"Accepted source video via {probe.EngineDescription}: {dialog.FileName}");
                return new ChosenSource(dialog.FileName, probe.HasAudio);
            }

            var keepLooking = ThemedPromptDialog.ShowChoice(
                owner,
                _paletteProvider(),
                "That is not a usable video file",
                $"NeoTools could not use this file as a video.{Environment.NewLine}{Environment.NewLine}{probe.Error}{Environment.NewLine}{Environment.NewLine}Would you like to keep looking?",
                "Keep Looking",
                "Cancel");

            if (!keepLooking)
            {
                return null;
            }
        }
    }

    private string? ChooseWritableDestination(IWin32Window? owner, string sourcePath)
    {
        while (true)
        {
            using var dialog = new SaveFileDialog
            {
                Title = "Save reversed video as",
                Filter = "All files (*.*)|*.*",
                AddExtension = false,
                OverwritePrompt = true,
                AutoUpgradeEnabled = true,
                InitialDirectory = Path.GetDirectoryName(sourcePath),
                FileName = BuildDefaultOutputFileName(sourcePath)
            };

            if (ShowDialog(dialog, owner) != DialogResult.OK)
            {
                return null;
            }

            var validation = ValidateDestination(sourcePath, dialog.FileName);
            if (validation.Success)
            {
                return dialog.FileName;
            }

            var keepChoosing = ThemedPromptDialog.ShowChoice(
                owner,
                _paletteProvider(),
                "That save location will not work",
                $"{validation.Error}{Environment.NewLine}{Environment.NewLine}Would you like to choose a different location?",
                "Choose Again",
                "Cancel");

            if (!keepChoosing)
            {
                return null;
            }
        }
    }

    private Task RenderAsync(IWin32Window? owner, FfmpegRunner runner, string sourcePath, string destinationPath, bool hasAudio)
    {
        using var cancellation = new CancellationTokenSource();
        using var progressDialog = new ProgressDialog(_paletteProvider(), "Reverse Video", "Rendering reversed video...");
        RenderResult? renderResult = null;
        Exception? renderException = null;
        var wasCancelled = false;

        progressDialog.CancelRequested += (_, _) => cancellation.Cancel();
        progressDialog.Shown += async (_, _) =>
        {
            try
            {
                var progress = new Progress<string>(status => progressDialog.SetStatus(status));
                renderResult = await runner.ReverseAsync(sourcePath, destinationPath, hasAudio, progress, cancellation.Token);
            }
            catch (OperationCanceledException)
            {
                wasCancelled = true;
                TryDeletePartialOutput(destinationPath);
            }
            catch (Exception ex)
            {
                renderException = ex;
                _logger.Error("Reverse Video render failed.", ex);
            }
            finally
            {
                if (!progressDialog.IsDisposed)
                {
                    progressDialog.Close();
                }
            }
        };

        ShowDialog(progressDialog, owner);

        if (wasCancelled)
        {
            ThemedPromptDialog.ShowMessage(owner, _paletteProvider(), "Reverse Video was cancelled", "The partial output file was removed.", "OK");
            return Task.CompletedTask;
        }

        if (renderException is not null)
        {
            ThemedPromptDialog.ShowMessage(owner, _paletteProvider(), "Reverse Video failed", renderException.Message, "OK");
            return Task.CompletedTask;
        }

        if (renderResult is { Success: true })
        {
            _logger.Info($"Reverse Video render completed: {destinationPath}");
            ThemedPromptDialog.ShowMessage(owner, _paletteProvider(), "Reverse Video complete", $"Saved reversed video to:{Environment.NewLine}{destinationPath}", "OK");
            return Task.CompletedTask;
        }

        ThemedPromptDialog.ShowMessage(
            owner,
            _paletteProvider(),
            "Reverse Video failed",
            renderResult?.Error ?? "FFmpeg did not complete the render.",
            "OK");
        return Task.CompletedTask;
    }

    private static DialogResult ShowDialog(FileDialog dialog, IWin32Window? owner)
    {
        return owner is null ? dialog.ShowDialog() : dialog.ShowDialog(owner);
    }

    private static DialogResult ShowDialog(Form dialog, IWin32Window? owner)
    {
        return owner is null ? dialog.ShowDialog() : dialog.ShowDialog(owner);
    }

    private static string BuildDefaultOutputFileName(string sourcePath)
    {
        var directory = Path.GetDirectoryName(sourcePath) ?? string.Empty;
        var name = Path.GetFileNameWithoutExtension(sourcePath);
        var extension = Path.GetExtension(sourcePath);

        return Path.Combine(directory, $"{name}-reversed{extension}");
    }

    private static DestinationValidation ValidateDestination(string sourcePath, string destinationPath)
    {
        try
        {
            var sourceFullPath = Path.GetFullPath(sourcePath);
            var destinationFullPath = Path.GetFullPath(destinationPath);
            if (string.Equals(sourceFullPath, destinationFullPath, StringComparison.OrdinalIgnoreCase))
            {
                return DestinationValidation.Fail("The output path cannot be the same file as the source video.");
            }

            var directory = Path.GetDirectoryName(destinationFullPath);
            if (string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory))
            {
                return DestinationValidation.Fail("The selected output folder does not exist.");
            }

            if (File.Exists(destinationFullPath))
            {
                using var existing = File.Open(destinationFullPath, FileMode.Open, FileAccess.Write, FileShare.None);
                return DestinationValidation.Ok();
            }

            var probePath = Path.Combine(directory, $".neotools-write-test-{Guid.NewGuid():N}.tmp");
            using (File.Create(probePath))
            {
            }

            File.Delete(probePath);
            return DestinationValidation.Ok();
        }
        catch (Exception ex)
        {
            return DestinationValidation.Fail($"NeoTools could not write to the selected destination: {ex.Message}");
        }
    }

    private static void TryDeletePartialOutput(string destinationPath)
    {
        try
        {
            if (File.Exists(destinationPath))
            {
                File.Delete(destinationPath);
            }
        }
        catch
        {
            // Best-effort cleanup after cancellation.
        }
    }

    private readonly record struct ChosenSource(string Path, bool HasAudio);

    private sealed record DestinationValidation(bool Success, string? Error)
    {
        public static DestinationValidation Ok() => new(true, null);

        public static DestinationValidation Fail(string error) => new(false, error);
    }
}
