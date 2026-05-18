# NeoTools

NeoTools is a small Windows 10+ quality-of-life toolkit for modern power users. It is designed around a tray icon first, with a compact paged window available from **Open** or tray-icon double-click.

## Current Scope

- Tray context menu:
  - Open
  - Reverse Video
  - Exit
- Generated tray icon:
  - Rounded dark grey background
  - Light grey under-eye mark designed for tray-size legibility
  - Matching embedded `.exe` icon for Explorer and taskbar surfaces
- Main window:
  - Paged Tools, Settings, and About views
  - Start with Windows toggle
  - Minimize on Startup toggle
  - Close Button Minimizes to Tray toggle
- Theme:
  - Automatically follows the current Windows app light/dark setting
- Storage:
  - User settings and logs live under `%APPDATA%\NeoTools`
  - Startup registration uses the current user's Windows Run registry key

## Reverse Video

Reverse Video prompts for any source file, probes it as a real video file, then asks for a save-as destination before rendering the reversed timeline.

The video engine intentionally uses only `ffmpeg.exe`. NeoTools does not stage or require `ffprobe.exe`, which keeps the portable payload roughly 100 MB smaller than carrying both tools.

## FFmpeg Staging

The repository is set up to embed a slim Windows FFmpeg binary into the published executable when the binary is present at:

```text
NeoTools\tools\ffmpeg\win-x64\slim\ffmpeg.exe
```

To stage the existing slim/essentials Vizmatic copy:

```powershell
.\scripts\Stage-FfmpegSlim.ps1
```

That script defaults to:

```text
E:\Production\Coding\vizmatic\vendor\windows\redist
```

It copies only `ffmpeg.exe`, not `ffprobe.exe`.

## Build

Regenerate the app icon if the icon artwork changes:

```powershell
.\scripts\Generate-AppIcon.ps1
```

```powershell
dotnet build .\NeoTools\NeoTools.csproj
```

## Publish Portable EXE

Stage FFmpeg first if the release should reverse videos without relying on PATH:

```powershell
.\scripts\Stage-FfmpegSlim.ps1
dotnet publish .\NeoTools\NeoTools.csproj -c Release -r win-x64
```

The project is configured for a self-contained single-file Windows executable. When FFmpeg is embedded, NeoTools extracts it to `%APPDATA%\NeoTools\Tools` on first use.

## License Notes

The staged Vizmatic FFmpeg build identifies as a Gyan `essentials_build` build with GPL enabled. If publishing binaries with embedded FFmpeg, include the relevant FFmpeg license and source-offer materials with the release.
