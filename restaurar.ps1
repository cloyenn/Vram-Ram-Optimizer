# VRAM & RAM Optimizer by cloyenn (GPL-3.0) — Restore original Windows settings from ajustes-originales.json
# and clear the session cache so Windows returns cleanly to normal.
param([switch]$Forzar)

$ErrorActionPreference = 'Continue'
. (Join-Path $PSScriptRoot 'comun.ps1')

if (-not (Test-Path -LiteralPath $fotoFile)) {
    Write-Host (T "No hay copia guardada (falta ajustes-originales.json): ejecuta Optimizar VRAM primero." "No backup found (ajustes-originales.json missing): run Optimize VRAM first.") -ForegroundColor Yellow
    return
}

$bootId = Get-BootSessionId
$cache = Read-EstadoSesion
$winOptimizado = Test-WindowsOptimizado
if (-not $Forzar -and (-not $winOptimizado) -and ($null -ne $cache) -and (-not $cache.optimizadoEnSesion)) {
    Write-Host (T "Windows ya esta en su estado normal (no hace falta reiniciar el Explorador)." "Windows is already at default state (no Explorer restart needed).") -ForegroundColor Cyan
    return
}

$foto = Get-Content -LiteralPath $fotoFile -Raw -Encoding UTF8 | ConvertFrom-Json
Write-Host (T ("Restaurando ajustes guardados el {0}..." -f $foto.fecha) ("Restoring settings saved on {0}..." -f $foto.fecha))

foreach ($e in @($foto.registro)) {
    if ($e.n -in 'WallPaper', 'UserPreferencesMask') { continue }
    try {
        if ($e.existe) { Set-Reg $e.k $e.n $e.t $e.v }
        elseif (Get-ItemProperty -Path $e.k -Name $e.n -ErrorAction SilentlyContinue) { Remove-ItemProperty -Path $e.k -Name $e.n }
    } catch { Write-Host (T ("   no se pudo restaurar {0}: {1}" -f $e.n, $_.Exception.Message) ("   could not restore {0}: {1}" -f $e.n, $_.Exception.Message)) -ForegroundColor Yellow }
}

if ($foto.efectos) {
    try { Set-Efectos $foto.efectos }
    catch { Write-Host (T ("   no se pudieron restaurar efectos: {0}" -f $_.Exception.Message) ("   could not restore effects: {0}" -f $_.Exception.Message)) -ForegroundColor Yellow }
}

$fondoOk = Resolve-FondoOriginal $foto
if ($fondoOk) { Set-Fondo $fondoOk } else { Set-Fondo '' }

foreach ($e in @($foto.registro)) {
    if ($e.n -notin 'WallPaper', 'UserPreferencesMask') { continue }
    try {
        if ($e.n -eq 'WallPaper' -and $fondoOk -and $e.v -and -not (Test-Path -LiteralPath $e.v)) {
            Set-Reg $e.k $e.n $e.t $fondoOk
        } elseif ($e.existe) {
            Set-Reg $e.k $e.n $e.t $e.v
        }
    } catch { Write-Host (T ("   no se pudo restaurar {0}" -f $e.n) ("   could not restore {0}" -f $e.n)) -ForegroundColor Yellow }
}

Send-CambioAjustes
Restart-Explorador
Write-EstadoSesion -optimizado $false -bootId $bootId

Write-Host (T "Ajustes de Windows y fondo restaurados correctamente (los programas cerrados no se reabren)." "Windows settings and wallpaper restored successfully (closed apps stay closed).") -ForegroundColor Green
