# GameMOD иконкасини чизади: тўқ фонда қизил ҳалқа ва оқ 4 парракли кулер.
# Ишлатиш: powershell -File tools\make-icon.ps1   ->  gamemod.ico
param([string]$Out = (Join-Path $PSScriptRoot '..\gamemod.ico'))
Add-Type -AssemblyName System.Drawing

function New-Frame([int]$S) {
    $bmp = New-Object System.Drawing.Bitmap $S, $S
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'
    $g.Clear([System.Drawing.Color]::Transparent)

    # юмалоқ бурчакли тўқ фон
    $r = $S * 0.22
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $path.AddArc(0, 0, $r, $r, 180, 90); $path.AddArc($S - $r - 1, 0, $r, $r, 270, 90)
    $path.AddArc($S - $r - 1, $S - $r - 1, $r, $r, 0, 90); $path.AddArc(0, $S - $r - 1, $r, $r, 90, 90)
    $path.CloseFigure()
    $bg = New-Object System.Drawing.Drawing2D.LinearGradientBrush (New-Object System.Drawing.Point 0, 0), (New-Object System.Drawing.Point $S, $S), ([System.Drawing.Color]::FromArgb(40, 40, 55)), ([System.Drawing.Color]::FromArgb(14, 14, 20))
    $g.FillPath($bg, $path)

    # қизил ҳалқа
    $c = $S / 2
    $ringW = [Math]::Max(1.5, $S * 0.07)
    $ringR = $S * 0.38
    $pen = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(230, 40, 60)), $ringW
    $g.DrawEllipse($pen, $c - $ringR, $c - $ringR, 2 * $ringR, 2 * $ringR)

    # оқ парраклар
    $white = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::White)
    $bl = $S * 0.27; $bw = $S * 0.15
    for ($i = 0; $i -lt 4; $i++) {
        $st = $g.Save()
        $g.TranslateTransform($c, $c)
        $g.RotateTransform(45 + $i * 90)
        $g.FillEllipse($white, - $bw / 2 + $S * 0.03, - $bl, $bw, $bl)
        $g.Restore($st)
    }
    # қизил марказ
    $hub = $S * 0.13
    $g.FillEllipse((New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(230, 40, 60))), $c - $hub / 2, $c - $hub / 2, $hub, $hub)
    $g.Dispose()
    return $bmp
}

$sizes = 16, 24, 32, 48, 64, 128, 256
$pngs = foreach ($s in $sizes) {
    $ms = New-Object System.IO.MemoryStream
    (New-Frame $s).Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    , $ms.ToArray()
}

# ICO файл: сарлавҳа + каталог + PNG кадрлар
$fs = [System.IO.File]::Create([System.IO.Path]::GetFullPath($Out))
$w = New-Object System.IO.BinaryWriter $fs
$w.Write([UInt16]0); $w.Write([UInt16]1); $w.Write([UInt16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $s = $sizes[$i]; $b = if ($s -ge 256) { 0 } else { $s }
    $w.Write([byte]$b); $w.Write([byte]$b); $w.Write([byte]0); $w.Write([byte]0)
    $w.Write([UInt16]1); $w.Write([UInt16]32)
    $w.Write([UInt32]$pngs[$i].Length); $w.Write([UInt32]$offset)
    $offset += $pngs[$i].Length
}
foreach ($p in $pngs) { $w.Write($p) }
$w.Close()

# кўриш учун PNG
(New-Frame 256).Save((Join-Path (Split-Path $Out) 'gamemod-preview.png'), [System.Drawing.Imaging.ImageFormat]::Png)
"OK -> $Out"
