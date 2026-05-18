param(
    [string] $SourceRoot = "E:\Production\Coding\vizmatic\vendor\windows\redist",
    [string] $DestinationRoot = "NeoTools\tools\ffmpeg\win-x64\slim"
)

$ErrorActionPreference = "Stop"

$repoRoot = Resolve-Path (Join-Path $PSScriptRoot "..")
$sourceFfmpeg = Join-Path $SourceRoot "ffmpeg.exe"
$sourceLicense = Join-Path $SourceRoot "LICENSE"
$sourceReadme = Join-Path $SourceRoot "README.md"
$destination = Join-Path $repoRoot $DestinationRoot
$destinationFfmpeg = Join-Path $destination "ffmpeg.exe"

if (-not (Test-Path -LiteralPath $sourceFfmpeg)) {
    throw "Could not find ffmpeg.exe at '$sourceFfmpeg'."
}

$versionOutput = & $sourceFfmpeg -version 2>&1 | Select-Object -First 1
if ($versionOutput -notmatch "essentials_build") {
    Write-Warning "The selected FFmpeg does not identify as an essentials/slim build: $versionOutput"
}

New-Item -ItemType Directory -Force -Path $destination | Out-Null
Copy-Item -LiteralPath $sourceFfmpeg -Destination $destinationFfmpeg -Force

if (Test-Path -LiteralPath $sourceLicense) {
    Copy-Item -LiteralPath $sourceLicense -Destination (Join-Path $destination "LICENSE") -Force
}

if (Test-Path -LiteralPath $sourceReadme) {
    Copy-Item -LiteralPath $sourceReadme -Destination (Join-Path $destination "README.ffmpeg.md") -Force
}

$sourceInfo = @(
    "FFmpeg source: $sourceFfmpeg"
    "Version: $versionOutput"
    "Staged: $(Get-Date -Format o)"
    "Only ffmpeg.exe is staged. NeoTools does not carry ffprobe.exe."
)
$sourceInfo | Set-Content -Path (Join-Path $destination "SOURCE.txt") -Encoding UTF8

Write-Host "Staged slim FFmpeg:"
Write-Host "  $destinationFfmpeg"
Write-Host "  $versionOutput"
