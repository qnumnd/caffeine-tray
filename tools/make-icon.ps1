# Generates Assets\Caffeine.ico and Assets\Caffeine.png (a simple coffee cup).
Add-Type -AssemblyName System.Drawing
$assets = Join-Path $PSScriptRoot '..\src\Caffeine\Assets'
New-Item -ItemType Directory -Force $assets | Out-Null

function New-CupBitmap([int]$size, [bool]$off) {
    $bmp = New-Object System.Drawing.Bitmap $size, $size, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'
    $g.PixelOffsetMode = 'HighQuality'
    $g.ScaleTransform($size / 256.0, $size / 256.0)

    if ($off) {
        # "Off" variant: cold, grey cup with no steam
        $brown = [System.Drawing.Color]::FromArgb(255, 0x9A, 0x9A, 0x9A)
        $dark  = [System.Drawing.Color]::FromArgb(255, 0x6E, 0x6E, 0x6E)
    } else {
        $brown = [System.Drawing.Color]::FromArgb(255, 0xB8, 0x6B, 0x35)
        $dark  = [System.Drawing.Color]::FromArgb(255, 0x7A, 0x3F, 0x1A)
        $steamC = [System.Drawing.Color]::FromArgb(220, 0xC8, 0xC8, 0xC8)
        $steam = New-Object System.Drawing.Pen $steamC, 14
        $steam.StartCap = 'Round'; $steam.EndCap = 'Round'
        foreach ($x in 82, 118, 154) {
            $g.DrawBezier($steam, $x, 92, ($x - 16), 70, ($x + 16), 52, $x, 28)
        }
    }

    # Handle
    $handle = New-Object System.Drawing.Pen $dark, 18
    $g.DrawEllipse($handle, 160, 118, 58, 58)

    # Body (rounded bottom)
    $body = New-Object System.Drawing.Drawing2D.GraphicsPath
    $body.AddLine(40, 104, 196, 104)
    $body.AddLine(196, 104, 188, 176)
    $body.AddArc(128, 140, 60, 60, 0, 90)
    $body.AddLine(158, 200, 78, 200)
    $body.AddArc(48, 140, 60, 60, 90, 90)
    $body.CloseFigure()
    $grad = New-Object System.Drawing.Drawing2D.LinearGradientBrush ([System.Drawing.Point]::new(0, 104)), ([System.Drawing.Point]::new(0, 200)), $brown, $dark
    $g.FillPath($grad, $body)

    # Saucer
    $saucer = New-Object System.Drawing.SolidBrush $dark
    $g.FillEllipse($saucer, 20, 204, 216, 28)

    $g.Dispose()
    return $bmp
}

function Write-Icon([string]$name, [bool]$off) {
$sizes = 16, 20, 24, 32, 40, 48, 64, 256
$pngs = foreach ($s in $sizes) {
    $b = New-CupBitmap $s $off
    $ms = New-Object System.IO.MemoryStream
    $b.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    if ($s -eq 256) { $b.Save((Join-Path $assets "$name.png"), [System.Drawing.Imaging.ImageFormat]::Png) }
    $b.Dispose()
    , $ms.ToArray()
}

$out = New-Object System.IO.MemoryStream
$w = New-Object System.IO.BinaryWriter $out
$w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $s = $sizes[$i]; $d = $pngs[$i]
    $dim = if ($s -ge 256) { 0 } else { $s }
    $w.Write([byte]$dim); $w.Write([byte]$dim); $w.Write([byte]0); $w.Write([byte]0)
    $w.Write([uint16]1); $w.Write([uint16]32)
    $w.Write([uint32]$d.Length); $w.Write([uint32]$offset)
    $offset += $d.Length
}
foreach ($d in $pngs) { $w.Write($d) }
$w.Flush()
[System.IO.File]::WriteAllBytes((Join-Path $assets "$name.ico"), $out.ToArray())
}

Write-Icon 'Caffeine' $false
Write-Icon 'CaffeineOff' $true
Write-Host "Icons written to $assets"
