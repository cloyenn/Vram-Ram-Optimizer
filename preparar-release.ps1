# Builds a clean GitHub Release package (ZIP + SHA256SUMS.txt) containing zero personal machine files.
param([string]$Version = 'v1.1.0')

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$root = $PSScriptRoot

$stageName = "VRAM-Optimizer-$Version-win64"
$relDir    = Join-Path $root 'release'
$stageDir  = Join-Path $relDir $stageName
$zipPath   = Join-Path $relDir ($stageName + '.zip')
$sumsPath  = Join-Path $relDir 'SHA256SUMS.txt'

if (Test-Path -LiteralPath $stageDir) { Remove-Item -LiteralPath $stageDir -Recurse -Force }
if (Test-Path -LiteralPath $zipPath)  { Remove-Item -LiteralPath $zipPath -Force }
New-Item -ItemType Directory -Path (Join-Path $stageDir 'fuente') -Force | Out-Null

# 1. Verify AST syntax of all PowerShell scripts
foreach ($psFile in @('comun.ps1', 'optimizar.ps1', 'restaurar.ps1', 'vram-reserva.ps1', 'fuente\compilar.ps1')) {
    $tok = $null; $err = $null
    [void][System.Management.Automation.Language.Parser]::ParseFile((Join-Path $root $psFile), [ref]$tok, [ref]$err)
    if ($err.Count -gt 0) { throw "Syntax errors in $psFile" }
}

# 2. Fresh reproducible compile (also updates root exe unless it is currently open)
$stageExe = Join-Path $stageDir 'VRAM Optimizer.exe'
& (Join-Path $root 'fuente\compilar.ps1') -NoShortcut -OutExe $stageExe

$rootExe = Join-Path $root 'VRAM Optimizer.exe'
$rootUpdated = $false
try {
    Copy-Item -LiteralPath $stageExe -Destination $rootExe -Force
    $rootUpdated = $true
} catch {
    Write-Warning "VRAM Optimizer.exe esta abierto ahora mismo; se genero la v1.1 dentro de release\, pero cierra la app y vuelve a ejecutar este script (o copia el .exe de release\) antes de hacer git push."
}

# 3. Run UI smoke check on compiled executable
$chk = Start-Process -FilePath $stageExe -ArgumentList '--check' -Wait -PassThru
if ($chk.ExitCode -ne 0) { throw "UI --check failed with exit code $($chk.ExitCode)" }

# 4. Stage clean files only (VRAM Optimizer.exe is already compiled inside $stageDir)
$rootFiles = @(
    'comun.ps1', 'optimizar.ps1', 'restaurar.ps1',
    'optimizar.cmd', 'restaurar.cmd', 'vram-reserva.cmd', 'vram-reserva.ps1',
    'README.md', 'LICENSE.txt', 'SECURITY.md'
)
foreach ($f in $rootFiles) {
    Copy-Item -LiteralPath (Join-Path $root $f) -Destination (Join-Path $stageDir $f) -Force
}
foreach ($f in @('VramOptimizer.cs', 'compilar.ps1', 'icono.ico')) {
    Copy-Item -LiteralPath (Join-Path $root "fuente\$f") -Destination (Join-Path $stageDir "fuente\$f") -Force
}

Compress-Archive -Path (Join-Path $stageDir '*') -DestinationPath $zipPath -Force

# 5. Generate SHA256SUMS.txt
$hashTargets = @(
    $zipPath,
    $stageExe,
    (Join-Path $stageDir 'comun.ps1'),
    (Join-Path $stageDir 'optimizar.ps1'),
    (Join-Path $stageDir 'restaurar.ps1'),
    (Join-Path $stageDir 'vram-reserva.ps1'),
    (Join-Path $stageDir 'fuente\VramOptimizer.cs')
)
$lines = foreach ($ht in $hashTargets) {
    $h = (Get-FileHash -LiteralPath $ht -Algorithm SHA256).Hash.ToLowerInvariant()
    $name = if ($ht -eq $zipPath) { [IO.Path]::GetFileName($ht) } else { $ht.Substring($stageDir.Length + 1).Replace('\', '/') }
    "$h  $name"
}
$lines | Set-Content -LiteralPath $sumsPath -Encoding UTF8

Write-Host "Release listo (root exe actualizado: $rootUpdated):" -ForegroundColor Green
Write-Host "  ZIP:  $zipPath"
Write-Host "  HASH: $sumsPath"
$lines
