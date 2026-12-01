$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$source = [Drawing.Bitmap]::new((Join-Path $PSScriptRoot 'ChamberSurfaces.png'))
$tiles = [byte[]]::new(2 * 256 * 256)
try {
    for ($tile = 0; $tile -lt 2; $tile++) {
        $small = [Drawing.Bitmap]::new(256, 256)
        $canvas = [Drawing.Graphics]::FromImage($small)
        try {
            $canvas.InterpolationMode = [Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
            $half = [int]($source.Height / 2)
            $canvas.DrawImage($source, [Drawing.Rectangle]::new(0,0,256,256), [Drawing.Rectangle]::new(2,$tile*$half+2,$source.Width-4,$half-4), [Drawing.GraphicsUnit]::Pixel)
            $offset = $tile * 65536
            $sum = 0
            for ($y = 0; $y -lt 256; $y++) {
                for ($x = 0; $x -lt 256; $x++) {
                    $c = $small.GetPixel($x,$y)
                    $luma = [int](.299*$c.R + .587*$c.G + .114*$c.B)
                    $tiles[$offset + 256*$y + $x] = $luma
                    $sum += $luma
                }
            }
            $mean = $sum / 65536.0
            for ($i = $offset; $i -lt $offset+65536; $i++) {
                $tiles[$i] = [byte][Math]::Max(0,[Math]::Min(255,[int](128 + 1.75*($tiles[$i]-$mean))))
            }
        } finally { $canvas.Dispose(); $small.Dispose() }
    }
    [IO.File]::WriteAllBytes((Join-Path (Split-Path -Parent $PSScriptRoot) 'Assets/Janhyang/Resources/ChamberMaterials.bytes'),$tiles)
} finally { $source.Dispose() }
