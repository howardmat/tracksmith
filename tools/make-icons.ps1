# Draws the Tracksmith icon (a music note on a blue rounded square) and writes every icon file the build needs.
# Run by hand when the artwork changes: powershell -File tools/make-icons.ps1
# Windows PowerShell 5.1 only (uses System.Drawing). Outputs are committed; nothing here runs in CI.
Add-Type -AssemblyName System.Drawing
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot

function New-IconBitmap([int]$size) {
    $bmp = New-Object System.Drawing.Bitmap $size, $size, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'
    $g.Clear([System.Drawing.Color]::Transparent)
    $u = $size / 18.0                       # artwork is drawn on an 18 x 18 grid
    $margin = 0.6 * $u
    $r = 4.2 * $u
    $rect = New-Object System.Drawing.RectangleF $margin, $margin, ($size - 2 * $margin), ($size - 2 * $margin)
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = 2 * $r
    $path.AddArc($rect.X, $rect.Y, $d, $d, 180, 90)
    $path.AddArc($rect.Right - $d, $rect.Y, $d, $d, 270, 90)
    $path.AddArc($rect.Right - $d, $rect.Bottom - $d, $d, $d, 0, 90)
    $path.AddArc($rect.X, $rect.Bottom - $d, $d, $d, 90, 90)
    $path.CloseFigure()
    $brush = New-Object System.Drawing.Drawing2D.LinearGradientBrush $rect, ([System.Drawing.Color]::FromArgb(255, 0, 120, 212)), ([System.Drawing.Color]::FromArgb(255, 0, 70, 140)), 90
    $g.FillPath($brush, $path)

    $white = [System.Drawing.Color]::White
    $pen = New-Object System.Drawing.Pen $white, (1.5 * $u * 1.1)
    $pen.LineJoin = 'Round'; $pen.StartCap = 'Round'; $pen.EndCap = 'Round'
    function P([double]$x, [double]$y) { New-Object System.Drawing.PointF ((($x - 8.7) * 1.1 + 9) * $u), ((($y - 9.4) * 1.1 + 9) * $u) }
    $g.DrawLines($pen, [System.Drawing.PointF[]]@((P 7 13), (P 7 5.5), (P 13 4.2), (P 13 11)))
    $fill = New-Object System.Drawing.SolidBrush $white
    foreach ($c in @(@(5.6, 13), @(11.6, 11.3))) {
        $p = P $c[0] $c[1]; $rad = 1.9 * $u * 1.1
        $g.FillEllipse($fill, ($p.X - $rad), ($p.Y - $rad), (2 * $rad), (2 * $rad))
    }
    $g.Dispose()
    return $bmp
}

function Get-PngBytes([int]$size) {
    $big = New-IconBitmap 1024
    $out = New-Object System.Drawing.Bitmap $size, $size, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($out)
    $g.InterpolationMode = 'HighQualityBicubic'; $g.PixelOffsetMode = 'HighQuality'; $g.SmoothingMode = 'HighQuality'
    $g.DrawImage($big, 0, 0, $size, $size); $g.Dispose(); $big.Dispose()
    $ms = New-Object System.IO.MemoryStream
    $out.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png); $out.Dispose()
    return , $ms.ToArray()
}

function Write-BE32([System.IO.BinaryWriter]$w, [uint32]$v) {
    $b = [BitConverter]::GetBytes($v); [Array]::Reverse($b); $w.Write($b)
}

# Windows .ico: a directory of PNG images.
$sizes = 16, 24, 32, 48, 64, 128, 256
$images = foreach ($s in $sizes) { , (Get-PngBytes $s) }
$ms = New-Object System.IO.MemoryStream
$w = New-Object System.IO.BinaryWriter $ms
$w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $s = $sizes[$i]; $dim = if ($s -ge 256) { 0 } else { $s }
    $w.Write([byte]$dim); $w.Write([byte]$dim); $w.Write([byte]0); $w.Write([byte]0)
    $w.Write([uint16]1); $w.Write([uint16]32); $w.Write([uint32]$images[$i].Length); $w.Write([uint32]$offset)
    $offset += $images[$i].Length
}
foreach ($img in $images) { $w.Write($img) }
[System.IO.File]::WriteAllBytes("$root\src\Tracksmith.App\Assets\tracksmith.ico", $ms.ToArray())

# Window icon used on every platform, and the Linux desktop icon.
[System.IO.File]::WriteAllBytes("$root\src\Tracksmith.App\Assets\tracksmith.png", (Get-PngBytes 256))

# macOS .icns: ic07 (128), ic08 (256), ic09 (512), ic10 (1024) hold PNG data.
$types = [ordered]@{ 'ic07' = 128; 'ic08' = 256; 'ic09' = 512; 'ic10' = 1024 }
$body = New-Object System.IO.MemoryStream
$bw = New-Object System.IO.BinaryWriter $body
foreach ($t in $types.Keys) {
    $png = Get-PngBytes $types[$t]
    $bw.Write([System.Text.Encoding]::ASCII.GetBytes($t)); Write-BE32 $bw ([uint32]($png.Length + 8)); $bw.Write($png)
}
$icns = New-Object System.IO.MemoryStream
$iw = New-Object System.IO.BinaryWriter $icns
$iw.Write([System.Text.Encoding]::ASCII.GetBytes('icns')); Write-BE32 $iw ([uint32]($body.Length + 8)); $iw.Write($body.ToArray())
[System.IO.File]::WriteAllBytes("$root\build\macos\Tracksmith.icns", $icns.ToArray())
Write-Host 'Icons written.'
