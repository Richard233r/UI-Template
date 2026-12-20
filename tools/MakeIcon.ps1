$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$root = Split-Path -Parent $PSScriptRoot
$sourcePath = 'C:/Users/liang/Downloads/obelisk-studio-image-040-0000.jpg'
$iconPath = Join-Path $root 'assets/avatar.ico'
$previewPath = Join-Path $root 'assets/avatar-preview.png'
$source = [Drawing.Bitmap]::FromFile($sourcePath)
$base = New-Object Drawing.Bitmap(256,256)
$graphics = [Drawing.Graphics]::FromImage($base)
try {
    $graphics.InterpolationMode = [Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $graphics.SmoothingMode = [Drawing.Drawing2D.SmoothingMode]::HighQuality
    $graphics.DrawImage($source,[Drawing.Rectangle]::new(0,0,256,256),[Drawing.Rectangle]::new(710,0,550,550),[Drawing.GraphicsUnit]::Pixel)
    $base.Save($previewPath,[Drawing.Imaging.ImageFormat]::Png)
    $frames = New-Object System.Collections.Generic.List[byte[]]
    $sizes = @(16,24,32,48,64,128,256)
    foreach ($size in $sizes) {
        $bitmap = New-Object Drawing.Bitmap($size,$size)
        $g = [Drawing.Graphics]::FromImage($bitmap)
        $memory = New-Object IO.MemoryStream
        try {
            $g.InterpolationMode = [Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
            $g.SmoothingMode = [Drawing.Drawing2D.SmoothingMode]::HighQuality
            $g.DrawImage($base,[Drawing.Rectangle]::new(0,0,$size,$size))
            $bitmap.Save($memory,[Drawing.Imaging.ImageFormat]::Png)
            $frames.Add($memory.ToArray())
        } finally { $memory.Dispose(); $g.Dispose(); $bitmap.Dispose() }
    }
    $output = [IO.File]::Create($iconPath)
    $writer = New-Object IO.BinaryWriter($output)
    try {
        $writer.Write([UInt16]0)
        $writer.Write([UInt16]1)
        $writer.Write([UInt16]$sizes.Count)
        $offset = 6 + 16 * $sizes.Count
        for ($i=0; $i -lt $sizes.Count; $i++) {
            $dimension = if ($sizes[$i] -eq 256) { 0 } else { $sizes[$i] }
            $writer.Write([byte]$dimension)
            $writer.Write([byte]$dimension)
            $writer.Write([byte]0)
            $writer.Write([byte]0)
            $writer.Write([UInt16]1)
            $writer.Write([UInt16]32)
            $writer.Write([UInt32]$frames[$i].Length)
            $writer.Write([UInt32]$offset)
            $offset += $frames[$i].Length
        }
        foreach ($frame in $frames) { $writer.Write($frame) }
    } finally { $writer.Dispose() }
    Write-Output ('Created icon: ' + $iconPath)
} finally { $graphics.Dispose(); $base.Dispose(); $source.Dispose() }
