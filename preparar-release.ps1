# Builds a clean GitHub Release package (ZIP + SHA256SUMS.txt) containing zero personal machine files.
param([string]$Version = 'v1.0.0')

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$root = $PSScriptRoot

# 1. Fresh reproducible compile without touching user's Desktop shortcut
& (Join-Path $root 'fuente\compilar.ps1') -NoShortcut

# 2. Verify AST syntax of all PowerShell scripts
foreach ($psFile in @('comun.ps1', 'optimizar.ps1', 'restaurar.ps1', 'fuente\compilar.ps1')) {
    $tok = $null; $err = $null
    [void][System.Management.Automation.Language.Parser]::ParseFile((Join-Path $root $psFile), [ref]$tok, [ref]$err)
    if ($err.Count -gt 0) { throw "Syntax errors in $psFile" }
}

# 3. Stage clean files only
$stageName = "VRAM-Optimizer-$Version-win64"
$relDir    = Join-Path $root 'release'
$stageDir  = Join-Path $relDir $stageName
$zipPath   = Join-Path $relDir ($stageName + '.zip')
$sumsPath  = Join-Path $relDir 'SHA256SUMS.txt'

if (Test-Path -LiteralPath $stageDir) { Remove-Item -LiteralPath $stageDir -Recurse -Force }
if (Test-Path -LiteralPath $zipPath)  { Remove-Item -LiteralPath $zipPath -Force }
New-Item -ItemType Directory -Path (Join-Path $stageDir 'fuente') -Force | Out-Null

$rootFiles = @(
    'VRAM Optimizer.exe', 'comun.ps1', 'optimizar.ps1', 'restaurar.ps1',
    'optimizar.cmd', 'restaurar.cmd', 'README.md', 'LICENSE.txt', 'SECURITY.md'
)
foreach ($f in $rootFiles) {
    Copy-Item -LiteralPath (Join-Path $root $f) -Destination (Join-Path $stageDir $f) -Force
}
foreach ($f in @('VramOptimizer.cs', 'compilar.ps1', 'icono.ico')) {
    Copy-Item -LiteralPath (Join-Path $root "fuente\$f") -Destination (Join-Path $stageDir "fuente\$f") -Force
}

Compress-Archive -Path (Join-Path $stageDir '*') -DestinationPath $zipPath -Force

# 4. Generate SHA256SUMS.txt
$hashTargets = @(
    $zipPath,
    (Join-Path $stageDir 'VRAM Optimizer.exe'),
    (Join-Path $stageDir 'comun.ps1'),
    (Join-Path $stageDir 'optimizar.ps1'),
    (Join-Path $stageDir 'restaurar.ps1'),
    (Join-Path $stageDir 'fuente\VramOptimizer.cs')
)
$lines = foreach ($ht in $hashTargets) {
    $h = (Get-FileHash -LiteralPath $ht -Algorithm SHA256).Hash.ToLowerInvariant()
    $name = if ($ht -eq $zipPath) { [IO.Path]::GetFileName($ht) } else { $ht.Substring($stageDir.Length + 1).Replace('\', '/') }
    "$h  $name"
}
$lines | Set-Content -LiteralPath $sumsPath -Encoding UTF8

Write-Host "Release listo:" -ForegroundColor Green
Write-Host "  ZIP:  $zipPath"
Write-Host "  HASH: $sumsPath"
$lines
