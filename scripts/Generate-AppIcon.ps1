param(
    [string] $OutputPath = "NeoTools\Assets\NeoTools.ico"
)

$ErrorActionPreference = "Stop"

$repoRoot = Resolve-Path (Join-Path $PSScriptRoot "..")
if (-not [System.IO.Path]::IsPathRooted($OutputPath)) {
    $OutputPath = Join-Path $repoRoot $OutputPath
}

Add-Type -AssemblyName System.Drawing

function New-RoundedRectanglePath {
    param(
        [System.Drawing.RectangleF] $Bounds,
        [float] $Radius
    )

    $diameter = $Radius * 2
    $path = [System.Drawing.Drawing2D.GraphicsPath]::new()
    $path.AddArc($Bounds.Left, $Bounds.Top, $diameter, $diameter, 180, 90)
    $path.AddArc($Bounds.Right - $diameter, $Bounds.Top, $diameter, $diameter, 270, 90)
    $path.AddArc($Bounds.Right - $diameter, $Bounds.Bottom - $diameter, $diameter, $diameter, 0, 90)
    $path.AddArc($Bounds.Left, $Bounds.Bottom - $diameter, $diameter, $diameter, 90, 90)
    $path.CloseFigure()
    return $path
}

function New-NeoToolsIconPng {
    param([int] $Size)

    $background = [System.Drawing.Color]::FromArgb(44, 46, 50)
    $glyph = [System.Drawing.Color]::FromArgb(206, 210, 216)
    $shadow = [System.Drawing.Color]::FromArgb(120, 14, 16, 18)

    $bitmap = [System.Drawing.Bitmap]::new($Size, $Size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    try {
        $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
        try {
            $graphics.Clear([System.Drawing.Color]::Transparent)
            $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
            $graphics.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality

            $inset = [Math]::Max(1.0, $Size * 0.06)
            $radius = [Math]::Max(4.0, $Size * 0.24)
            $bounds = [System.Drawing.RectangleF]::new($inset, $inset, $Size - ($inset * 2), $Size - ($inset * 2))
            $backgroundPath = New-RoundedRectanglePath -Bounds $bounds -Radius $radius
            try {
                $backgroundBrush = [System.Drawing.SolidBrush]::new($background)
                try {
                    $graphics.FillPath($backgroundBrush, $backgroundPath)
                }
                finally {
                    $backgroundBrush.Dispose()
                }
            }
            finally {
                $backgroundPath.Dispose()
            }

            $stroke = [Math]::Max(1.55, $Size * 0.105)
            $underlineStroke = [Math]::Max(1.35, $Size * 0.085)
            $pupil = [Math]::Max(2.35, $Size * 0.17)

            $left = [System.Drawing.PointF]::new($Size * 0.22, $Size * 0.43)
            $right = [System.Drawing.PointF]::new($Size * 0.78, $Size * 0.43)
            $upperLeft = [System.Drawing.PointF]::new($Size * 0.34, $Size * 0.25)
            $upperRight = [System.Drawing.PointF]::new($Size * 0.66, $Size * 0.25)
            $lowerRight = [System.Drawing.PointF]::new($Size * 0.66, $Size * 0.60)
            $lowerLeft = [System.Drawing.PointF]::new($Size * 0.34, $Size * 0.60)

            $eyePath = [System.Drawing.Drawing2D.GraphicsPath]::new()
            try {
                $eyePath.AddBezier($left, $upperLeft, $upperRight, $right)
                $eyePath.AddBezier($right, $lowerRight, $lowerLeft, $left)

                $shadowPen = [System.Drawing.Pen]::new($shadow, $stroke + 0.8)
                try {
                    $shadowPen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
                    $shadowPen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
                    $shadowPen.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round
                    $graphics.DrawPath($shadowPen, $eyePath)
                }
                finally {
                    $shadowPen.Dispose()
                }

                $glyphPen = [System.Drawing.Pen]::new($glyph, $stroke)
                try {
                    $glyphPen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
                    $glyphPen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
                    $glyphPen.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round
                    $graphics.DrawPath($glyphPen, $eyePath)
                }
                finally {
                    $glyphPen.Dispose()
                }
            }
            finally {
                $eyePath.Dispose()
            }

            $pupilBrush = [System.Drawing.SolidBrush]::new($glyph)
            try {
                $pupilBounds = [System.Drawing.RectangleF]::new(($Size - $pupil) / 2, ($Size * 0.43) - ($pupil / 2), $pupil, $pupil)
                $graphics.FillEllipse($pupilBrush, $pupilBounds)
            }
            finally {
                $pupilBrush.Dispose()
            }

            $underlinePen = [System.Drawing.Pen]::new($glyph, $underlineStroke)
            try {
                $underlinePen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
                $underlinePen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
                $graphics.DrawBezier(
                    $underlinePen,
                    [System.Drawing.PointF]::new($Size * 0.31, $Size * 0.73),
                    [System.Drawing.PointF]::new($Size * 0.42, $Size * 0.80),
                    [System.Drawing.PointF]::new($Size * 0.58, $Size * 0.80),
                    [System.Drawing.PointF]::new($Size * 0.69, $Size * 0.73))
            }
            finally {
                $underlinePen.Dispose()
            }
        }
        finally {
            $graphics.Dispose()
        }

        $stream = [System.IO.MemoryStream]::new()
        try {
            $bitmap.Save($stream, [System.Drawing.Imaging.ImageFormat]::Png)
            return $stream.ToArray()
        }
        finally {
            $stream.Dispose()
        }
    }
    finally {
        $bitmap.Dispose()
    }
}

$sizes = @(16, 20, 24, 32, 48, 64, 128, 256)
$images = foreach ($size in $sizes) {
    [pscustomobject]@{
        Size = $size
        Bytes = New-NeoToolsIconPng -Size $size
    }
}

$outputDirectory = Split-Path -Parent $OutputPath
New-Item -ItemType Directory -Force -Path $outputDirectory | Out-Null

$file = [System.IO.File]::Create($OutputPath)
try {
    $writer = [System.IO.BinaryWriter]::new($file)
    try {
        $writer.Write([UInt16]0)
        $writer.Write([UInt16]1)
        $writer.Write([UInt16]$images.Count)

        $offset = 6 + (16 * $images.Count)
        foreach ($image in $images) {
            $dimensionByte = if ($image.Size -eq 256) { [byte]0 } else { [byte]$image.Size }
            $writer.Write($dimensionByte)
            $writer.Write($dimensionByte)
            $writer.Write([byte]0)
            $writer.Write([byte]0)
            $writer.Write([UInt16]1)
            $writer.Write([UInt16]32)
            $writer.Write([UInt32]$image.Bytes.Length)
            $writer.Write([UInt32]$offset)
            $offset += $image.Bytes.Length
        }

        foreach ($image in $images) {
            $writer.Write([byte[]]$image.Bytes)
        }
    }
    finally {
        $writer.Dispose()
    }
}
finally {
    $file.Dispose()
}

Write-Host "Generated app icon: $OutputPath"
