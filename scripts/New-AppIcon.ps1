#Requires -Version 5.1
<#
.SYNOPSIS
    Generates QBMidicon/Resources/QBMidicon.ico and docs/images/app-icon-preview.png
    using the official qb logo from QBMidicon/Resources/QB.ico.
#>
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

Add-Type -AssemblyName System.Drawing

$repoRoot = Split-Path -Parent $PSScriptRoot
$qbIcoPath = Join-Path $repoRoot 'QBMidicon\Resources\QB.ico'
$outIcoPath = Join-Path $repoRoot 'QBMidicon\Resources\QBMidicon.ico'
$previewPath = Join-Path $repoRoot 'docs\images\app-icon-preview.png'

if (-not (Test-Path $qbIcoPath)) {
    throw "Official QB.ico not found: $qbIcoPath"
}

# 1. Parse QB.ico to extract the 16x16 frame (raw) and 256x256 PNG frame (official qb logo)
$qbBytes = [System.IO.File]::ReadAllBytes($qbIcoPath)
$count = [BitConverter]::ToUInt16($qbBytes, 4)

$frame16Data = $null
$logo256Png = $null

for ($i = 0; $i -lt $count; $i++) {
    $entryOffset = 6 + ($i * 16)
    $w = $qbBytes[$entryOffset]
    $size = [BitConverter]::ToUInt32($qbBytes, $entryOffset + 8)
    $offset = [BitConverter]::ToUInt32($qbBytes, $entryOffset + 12)
    $actualW = if ($w -eq 0) { 256 } else { [int]$w }

    if ($actualW -eq 16) {
        $frame16Data = New-Object byte[] $size
        [Array]::Copy($qbBytes, [int]$offset, $frame16Data, 0, [int]$size)
    }
    elseif ($actualW -eq 256) {
        $logo256Png = New-Object byte[] $size
        [Array]::Copy($qbBytes, [int]$offset, $logo256Png, 0, [int]$size)
    }
}

if ($null -eq $frame16Data -or $null -eq $logo256Png) {
    throw "Required 16x16 or 256x256 frame missing in QB.ico"
}

function New-RoundedRectPath {
    param([float]$x, [float]$y, [float]$w, [float]$h, [float]$r)
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = $r * 2
    $path.AddArc($x, $y, $d, $d, 180, 90)
    $path.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $path.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $path.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $path.CloseFigure()
    return $path
}

function Render-MasterIcon {
    param([System.Drawing.Bitmap]$logoBitmap, [int]$canvasSize = 512)

    $bmp = New-Object System.Drawing.Bitmap($canvasSize, $canvasSize, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    try {
        $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
        $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
        $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
        $g.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality
        $g.Clear([System.Drawing.Color]::Transparent)

        $scale = $canvasSize / 256.0
        $g.ScaleTransform($scale, $scale)

        $whiteBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::White)
        $blackBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::Black)
        $tilePen = New-Object System.Drawing.Pen([System.Drawing.Color]::Black, 8.0)

        # White rounded square tile with transparent exterior
        $tilePath = New-RoundedRectPath 14 14 228 228 40
        $g.FillPath($whiteBrush, $tilePath)
        $g.DrawPath($tilePen, $tilePath)
        $tilePath.Dispose()

        # Central motif: black rounded rectangle with bold white "MIDI" only
        $rectX = 32.0
        $rectY = 56.0
        $rectW = 192.0
        $rectH = 98.0
        $badgePath = New-RoundedRectPath $rectX $rectY $rectW $rectH 14
        $g.FillPath($blackBrush, $badgePath)
        $badgePath.Dispose()

        # Draw bold "MIDI" precisely centered inside the black rectangle using GraphicsPath bounds
        $fontFamily = New-Object System.Drawing.FontFamily('Segoe UI')
        $textPath = New-Object System.Drawing.Drawing2D.GraphicsPath
        $sf = New-Object System.Drawing.StringFormat([System.Drawing.StringFormat]::GenericTypographic)
        try {
            $textPath.AddString(
                'MIDI',
                $fontFamily,
                [int][System.Drawing.FontStyle]::Bold,
                74.0,
                (New-Object System.Drawing.PointF(0, 0)),
                $sf)
            $bounds = $textPath.GetBounds()
            $targetCenterX = $rectX + ($rectW / 2.0)
            $targetCenterY = $rectY + ($rectH / 2.0)
            $dx = $targetCenterX - ($bounds.X + ($bounds.Width / 2.0))
            $dy = $targetCenterY - ($bounds.Y + ($bounds.Height / 2.0))
            $matrix = New-Object System.Drawing.Drawing2D.Matrix
            $matrix.Translate([float]$dx, [float]$dy)
            $textPath.Transform($matrix)
            $matrix.Dispose()
            $g.FillPath($whiteBrush, $textPath)
        }
        finally {
            $sf.Dispose()
            $textPath.Dispose()
            $fontFamily.Dispose()
        }

        # Official qb logo overlay in bottom-right (same scale/halo convention as QBDrumMap)
        $logoSize = 102
        $logoX = 146
        $logoY = 146
        $g.FillEllipse($whiteBrush, $logoX - 4, $logoY - 4, $logoSize + 8, $logoSize + 8)
        $g.DrawImage($logoBitmap, (New-Object System.Drawing.Rectangle($logoX, $logoY, $logoSize, $logoSize)))

        $whiteBrush.Dispose()
        $blackBrush.Dispose()
        $tilePen.Dispose()
    }
    finally {
        $g.Dispose()
    }
    return $bmp
}

function Resize-Bitmap {
    param([System.Drawing.Bitmap]$src, [int]$size)
    $dst = New-Object System.Drawing.Bitmap($size, $size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($dst)
    try {
        $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
        $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
        $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
        $g.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality
        $g.Clear([System.Drawing.Color]::Transparent)
        $g.DrawImage($src, (New-Object System.Drawing.Rectangle(0, 0, $size, $size)))
    }
    finally {
        $g.Dispose()
    }
    return $dst
}

function Get-PngBytes {
    param([System.Drawing.Bitmap]$bmp)
    $ms = New-Object System.IO.MemoryStream
    try {
        $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
        return $ms.ToArray()
    }
    finally {
        $ms.Dispose()
    }
}

# Load official 256px qb logo
$logoMs = New-Object System.IO.MemoryStream(, $logo256Png)
$logoBmp = New-Object System.Drawing.Bitmap($logoMs)

$masterBmp = Render-MasterIcon -logoBitmap $logoBmp -canvasSize 512

# Sizes: 16 (official qb logo preserved for title bar), 24..256 (QBMidicon MIDI badge + qb logo)
$newSizes = @(24, 32, 48, 64, 128, 256)
$renderedBitmaps = @{}
$pngFrames = @{}

foreach ($s in $newSizes) {
    $resized = Resize-Bitmap -src $masterBmp -size $s
    $renderedBitmaps[$s] = $resized
    $pngFrames[$s] = Get-PngBytes -bmp $resized
}

# 2. Pack multi-size ICO (16px original BMP + 24..256px PNG)
$allFrames = @()
$allFrames += [pscustomobject]@{ Size = 16; Data = $frame16Data }
foreach ($s in $newSizes) {
    $allFrames += [pscustomobject]@{ Size = $s; Data = $pngFrames[$s] }
}

$icoMs = New-Object System.IO.MemoryStream
$bw = New-Object System.IO.BinaryWriter($icoMs)
try {
    # ICONDIR
    $bw.Write([UInt16]0)
    $bw.Write([UInt16]1)
    $bw.Write([UInt16]$allFrames.Count)

    $dataOffset = 6 + (16 * $allFrames.Count)
    foreach ($f in $allFrames) {
        $dim = if ($f.Size -eq 256) { [byte]0 } else { [byte]$f.Size }
        $bw.Write($dim)
        $bw.Write($dim)
        $bw.Write([byte]0)
        $bw.Write([byte]0)
        $bw.Write([UInt16]1)
        $bw.Write([UInt16]32)
        $bw.Write([UInt32]$f.Data.Length)
        $bw.Write([UInt32]$dataOffset)
        $dataOffset += $f.Data.Length
    }

    foreach ($f in $allFrames) {
        $bw.Write([byte[]]$f.Data)
    }

    $bw.Flush()
    [System.IO.File]::WriteAllBytes($outIcoPath, $icoMs.ToArray())
}
finally {
    $bw.Dispose()
    $icoMs.Dispose()
}

# 3. Generate light/dark comparison preview PNG (256, 128, 64, 48, 32, 24, 16px)
$previewSizes = @(256, 128, 64, 48, 32, 24, 16)
$icon16 = New-Object System.Drawing.Icon($qbIcoPath, 16, 16)
$bmp16 = $icon16.ToBitmap()
$icon16.Dispose()
$renderedBitmaps[16] = $bmp16

$previewW = 860
$previewH = 660
$preview = New-Object System.Drawing.Bitmap($previewW, $previewH, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$pg = [System.Drawing.Graphics]::FromImage($preview)
try {
    $pg.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
    $pg.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::ClearTypeGridFit

    $lightBg = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 245, 246, 248))
    $darkBg = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 27, 30, 36))
    $lightText = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 37, 44, 55))
    $darkText = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 230, 232, 237))
    $fontTitle = New-Object System.Drawing.Font('Segoe UI', 12, [System.Drawing.FontStyle]::Bold)
    $fontLabel = New-Object System.Drawing.Font('Segoe UI', 9, [System.Drawing.FontStyle]::Regular)

    $halfH = $previewH / 2
    $pg.FillRectangle($lightBg, 0, 0, $previewW, $halfH)
    $pg.FillRectangle($darkBg, 0, $halfH, $previewW, $halfH)

    $pg.DrawString('QBMidicon App Icon Preview — Light Background (#F5F6F8)', $fontTitle, $lightText, 24, 16)
    $pg.DrawString('QBMidicon App Icon Preview — Dark Background (#1B1E24)', $fontTitle, $darkText, 24, $halfH + 16)

    foreach ($row in 0..1) {
        $baseY = if ($row -eq 0) { 54 } else { $halfH + 54 }
        $textBrush = if ($row -eq 0) { $lightText } else { $darkText }
        $x = 28
        foreach ($s in $previewSizes) {
            $y = $baseY + (256 - $s)
            $pg.DrawImage($renderedBitmaps[$s], $x, $y, $s, $s)
            $label = "${s}px"
            $pg.DrawString($label, $fontLabel, $textBrush, $x, $baseY + 262)
            $x += [Math]::Max($s, 40) + 26
        }
    }

    $previewDir = Split-Path -Parent $previewPath
    if (-not (Test-Path $previewDir)) {
        New-Item -ItemType Directory -Path $previewDir -Force | Out-Null
    }
    $preview.Save($previewPath, [System.Drawing.Imaging.ImageFormat]::Png)

    $lightBg.Dispose()
    $darkBg.Dispose()
    $lightText.Dispose()
    $darkText.Dispose()
    $fontTitle.Dispose()
    $fontLabel.Dispose()
}
finally {
    $pg.Dispose()
    $preview.Dispose()
}

foreach ($bmp in $renderedBitmaps.Values) {
    $bmp.Dispose()
}
$masterBmp.Dispose()
$logoBmp.Dispose()
$logoMs.Dispose()

Write-Output "Generated: $outIcoPath"
Write-Output "Generated: $previewPath"
