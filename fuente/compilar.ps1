# Compiles "VRAM Optimizer.exe" from fuente\VramOptimizer.cs using Windows' built-in .NET 4 C# compiler.
# Generates the modern 'Vr' icon and optionally creates a Desktop shortcut.
param([switch]$NoShortcut, [string]$OutExe = "")

$ErrorActionPreference = 'Stop'
$raiz = Split-Path $PSScriptRoot -Parent
$csc  = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $csc)) {
    throw "No se encuentra el compilador C# de .NET Framework 4 en: $csc"
}

$ico = Join-Path $PSScriptRoot 'icono.ico'
$exe = if ([string]::IsNullOrWhiteSpace($OutExe)) { Join-Path $raiz 'VRAM Optimizer.exe' } else { $OutExe }

Add-Type -AssemblyName System.Drawing
function New-EmberIconPng([int]$s) {
    $bmp = New-Object Drawing.Bitmap $s, $s
    $g = [Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'
    $g.PixelOffsetMode = 'HighQuality'
    $rad = [Math]::Max(4, [int]([Math]::Round($s * 0.25)))
    $path = New-Object Drawing.Drawing2D.GraphicsPath
    $path.AddArc(1, 1, $rad, $rad, 180, 90)
    $path.AddArc($s - $rad - 2, 1, $rad, $rad, 270, 90)
    $path.AddArc($s - $rad - 2, $s - $rad - 2, $rad, $rad, 0, 90)
    $path.AddArc(1, $s - $rad - 2, $rad, $rad, 90, 90)
    $path.CloseFigure()

    $rcAll = New-Object Drawing.Rectangle 0, 0, $s, $s
    $bgBrush = New-Object Drawing.Drawing2D.LinearGradientBrush $rcAll, ([Drawing.Color]::FromArgb(38, 25, 29)), ([Drawing.Color]::FromArgb(20, 25, 36)), 135
    $borderBrush = New-Object Drawing.Drawing2D.LinearGradientBrush $rcAll, ([Drawing.Color]::FromArgb(255, 128, 56)), ([Drawing.Color]::FromArgb(56, 189, 248)), 35
    $borderPen = New-Object Drawing.Pen $borderBrush, ([float][Math]::Max(1.2, $s * 0.06))
    $g.FillPath($bgBrush, $path)
    $g.DrawPath($borderPen, $path)

    $vPen = New-Object Drawing.Pen ([Drawing.Color]::FromArgb(255, 128, 56)), ([float][Math]::Max(1.6, $s * 0.095))
    $vPen.StartCap = 'Round'
    $vPen.EndCap = 'Round'
    $vPen.LineJoin = 'Round'
    $vPts = [Drawing.PointF[]]@(
        (New-Object Drawing.PointF ($s * 0.235), ($s * 0.28)),
        (New-Object Drawing.PointF ($s * 0.375), ($s * 0.72)),
        (New-Object Drawing.PointF ($s * 0.515), ($s * 0.28))
    )
    $g.DrawLines($vPen, $vPts)

    $rPen = New-Object Drawing.Pen ([Drawing.Color]::FromArgb(56, 189, 248)), ([float][Math]::Max(1.5, $s * 0.088))
    $rPen.StartCap = 'Round'
    $rPen.EndCap = 'Round'
    $rPen.LineJoin = 'Round'
    $g.DrawLine($rPen, [float]($s * 0.605), [float]($s * 0.43), [float]($s * 0.605), [float]($s * 0.72))
    $g.DrawBezier(
        $rPen,
        [float]($s * 0.605), [float]($s * 0.51),
        [float]($s * 0.625), [float]($s * 0.42),
        [float]($s * 0.705), [float]($s * 0.41),
        [float]($s * 0.765), [float]($s * 0.45)
    )

    $rPen.Dispose()
    $vPen.Dispose()
    $borderPen.Dispose()
    $borderBrush.Dispose()
    $bgBrush.Dispose()
    $path.Dispose()
    $g.Dispose()
    $ms = New-Object IO.MemoryStream
    $bmp.Save($ms, [Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
    return , $ms.ToArray()
}

$tam = 16, 32, 48, 256
$pngs = @($tam | ForEach-Object { , (New-EmberIconPng $_) })
$ms = New-Object IO.MemoryStream
$w = New-Object IO.BinaryWriter $ms
$w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$tam.Count)
$off = 6 + 16 * $tam.Count
for ($i = 0; $i -lt $tam.Count; $i++) {
    $d = if ($tam[$i] -ge 256) { 0 } else { $tam[$i] }
    $w.Write([byte]$d); $w.Write([byte]$d); $w.Write([byte]0); $w.Write([byte]0)
    $w.Write([uint16]1); $w.Write([uint16]32); $w.Write([uint32]$pngs[$i].Length); $w.Write([uint32]$off)
    $off += $pngs[$i].Length
}
foreach ($b in $pngs) { $w.Write([byte[]]$b) }
[IO.File]::WriteAllBytes($ico, $ms.ToArray())

& $csc /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 "/win32icon:$ico" "/out:$exe" `
    /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Management.dll /r:System.Core.dll (Join-Path $PSScriptRoot 'VramOptimizer.cs')
if ($LASTEXITCODE -ne 0) { throw "No se pudo compilar VramOptimizer.cs." }
Write-Host "Compilado: $exe"

if (-not $NoShortcut) {
    $lnk = Join-Path ([Environment]::GetFolderPath('Desktop')) 'VRAM Optimizer.lnk'
    $sc = (New-Object -ComObject WScript.Shell).CreateShortcut($lnk)
    $sc.TargetPath = $exe
    $sc.WorkingDirectory = $raiz
    $sc.IconLocation = "$exe,0"
    $sc.Description = 'VRAM & RAM Optimizer by cloyenn'
    $sc.Save()
    Write-Host "Acceso directo: $lnk"
}
