# VRAM & RAM Optimizer by cloyenn (GPL-3.0) — Optimize Windows VRAM/RAM & close selected background apps.
# Uses a session mini-cache (estado-sesion.json + live check) to skip redundant Windows tweaks
# and avoid unnecessary Explorer restarts (black screen) when Windows is already optimized.
#
#   -Simular        Dry-run preview without changing settings or closing programs.
#   -NuevaFoto      Re-capture current Windows state as baseline backup (run while unoptimized).
#   -CerrarCsv      Comma-separated list of process names selected in the GUI.
#   -SoloAjustes    Apply Windows tweaks + safe RAM trim only, closing no programs.
#   -SoloRam        Safe RAM trim only (no apps closed, no Windows registry tweaks).
#   -ForzarWindows  Force re-applying Windows tweaks and restarting Explorer even if cached.
#   -AplicarTweak   Apply one individual internal Windows tweak ID safely.
#   -RevertirTweak  Revert one individual internal Windows tweak ID cleanly.
param(
    [switch]$Simular,
    [switch]$NuevaFoto,
    [switch]$SoloAjustes,
    [switch]$SoloRam,
    [switch]$ForzarWindows,
    [string]$AplicarTweak,
    [string]$RevertirTweak,
    [AllowEmptyString()][string]$CerrarCsv
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'comun.ps1')

$cerrar = @(
    'brave', 'chrome', 'msedge', 'firefox', 'opera', 'opera_gx', 'vivaldi', 'arc',
    'Discord', 'Spotify', 'WhatsApp', 'WhatsApp.Root', 'Telegram', 'Slack', 'Teams', 'ms-teams', 'claude',
    'steamwebhelper', 'EpicWebHelper', 'Wallpaper32', 'wallpaper64',
    'Widgets', 'WidgetService', 'XboxPcApp', 'XboxPcAppFT', 'GameBar',
    'CrossDeviceResume', 'PhoneExperienceHost', 'SearchHost', 'TabTip', 'TextInputHost',
    'Taskmgr', 'NVIDIA Overlay', 'nvsphelper64'
)

$protegidos = @(
    'dwm', 'explorer', 'csrss', 'System', 'Idle', 'Registry', 'Memory Compression', 'Secure System', 'smss', 'wininit', 'winlogon', 'services', 'lsass',
    'svchost', 'sihost', 'ShellHost', 'StartMenuExperienceHost', 'ShellExperienceHost', 'ctfmon', 'fontdrvhost',
    'LogonUI', 'LockApp', 'audiodg', 'dllhost', 'RuntimeBroker', 'taskhostw', 'ApplicationFrameHost',
    'WmiPrvSE', 'dasHost', 'spoolsv', 'SearchIndexer', 'conhost', 'OpenConsole', 'WindowsTerminal', 'cmd', 'powershell', 'pwsh',
    'backgroundTaskHost', 'MoUsoCoreWorker', 'UsoClient', 'smartscreen', 'SecurityHealthHost', 'SecHealthUI',
    'UserOOBEBroker', 'SystemSettings', 'SystemSettingsBroker', 'CredentialUIBroker', 'consent', 'CompPkgSrv',
    'PickerHost', 'MusNotification', 'MusNotificationUx', 'DeviceCensus', 'CompatTelRunner', 'AggregatorHost',
    'unsecapp', 'WUDFHost', 'upfc', 'tiworker', 'TrustedInstaller', 'PresentationFontCache', 'sppsvc', 'SgrmBroker',
    'uhssvc', 'SettingSyncHost', 'prevhost', 'mobsync', 'FileCoAuth', 'GameBarFTServer', 'GameBarPresenceWriter',
    'WindowsPackageManagerServer', 'wsl', 'wslservice', 'vmmem',
    'nvcontainer', 'NVDisplay.Container', 'nvvsvc', 'nvxdsync', 'RadeonSoftware', 'AMDRSServ', 'cncmd', 'atiesrxx', 'atieclxx',
    'igfxCUIService', 'igfxEM', 'igfxHK', 'igfxTray', 'OneApp.IGCC.WinService', 'IntelCpHDCPSvc',
    'RtkAudUService64', 'RAVBg64', 'NahimicService', 'DolbyDAX2API',
    'MsMpEng', 'MpDefenderCoreService', 'NisSrv', 'SecurityHealthService', 'SecurityHealthSystray',
    'EasyAntiCheat', 'EasyAntiCheat_EOS', 'BEService', 'vgc', 'vgk', 'vgtray', 'faceitclient', 'faceitservice',
    'RiotClientServices', 'RockstarService', 'PlayStationPC',
    'VRAM Optimizer', 'Modo Juego', 'vodka', 'game_scarlett_master'
)

$mantenerAuto = @('vodka-launcher', 'steam', 'EpicGamesLauncher', 'Battle.net', 'EADesktop', 'UbisoftConnect', 'GOGGalaxy', 'Playnite.DesktopApp', 'Antigravity', 'Code', 'devenv', 'obs64', 'obs32', 'tailscale-ipn', 'tailscaled')

function Test-Protegido($p, [double]$procVramMb = 0) {
    if ($protegidos -contains $p.ProcessName) { return $true }
    # Protect any active high-VRAM demanding PC game automatically unless explicitly in background app close list.
    if ($procVramMb -ge 500 -and ($cerrar -notcontains $p.ProcessName) -and ($mantenerAuto -notcontains $p.ProcessName)) { return $true }
    return $false
}

if ($NuevaFoto -or -not (Test-Path -LiteralPath $fotoFile)) {
    if (-not $Simular) {
        Save-Foto
        Write-Host (T "Copia de seguridad guardada en ajustes-originales.json (Restaurar la devuelve)." "Backup saved to ajustes-originales.json (Restore reverts it).") -ForegroundColor Cyan
    } else {
        Write-Host (T "Simulacion: crearia la copia inicial en ajustes-originales.json." "Simulation: would create initial backup in ajustes-originales.json.") -ForegroundColor Cyan
    }
} else {
    if (-not $Simular) { Ensure-FotoKeys }
}

if ($AplicarTweak -or $RevertirTweak) {
    $tid = if ($RevertirTweak) { $RevertirTweak } else { $AplicarTweak }
    $isRev = [bool]$RevertirTweak
    if ($Simular) {
        Write-Host ((T "Simulacion tweak Windows '{0}' (revertir={1})." "Simulation Windows tweak '{0}' (revert={1}).") -f $tid, $isRev) -ForegroundColor Cyan
        return
    }
    Invoke-SingleTweak -tweakId $tid -revert $isRev
    $bootId = Get-BootSessionId
    $winOpt = Test-WindowsOptimizado
    Write-EstadoSesion -optimizado $winOpt -bootId $bootId -SoloApps:$winOpt
    if ($isRev) {
        Write-Host ((T "Ajuste de Windows revertido: {0}." "Windows tweak reverted: {0}.") -f $tid) -ForegroundColor Green
    } else {
        Write-Host ((T "Ajuste de Windows aplicado: {0}." "Windows tweak applied: {0}.") -f $tid) -ForegroundColor Green
    }
    return
}

$bootId = Get-BootSessionId
$cache = Read-EstadoSesion
$cacheValida = ($null -ne $cache) -and ($cache.bootId -eq $bootId) -and ([bool]$cache.optimizadoEnSesion)
$winYaOptimizado = Test-WindowsOptimizado
$saltarWindows = (-not $ForzarWindows) -and $winYaOptimizado -and ($cacheValida -or (Test-Path -LiteralPath $fotoFile))

$meta = Get-ProcessTreeMetadata
$parents = $meta.Parents
$wvOwners = $meta.WebViewOwners

# Never close this script or any ancestor window/console/GUI that spawned it.
$mios = @{}
$curPid = $PID
while ($curPid -and -not $mios.ContainsKey($curPid)) {
    $mios[$curPid] = 1
    if ($parents.ContainsKey($curPid)) { $curPid = $parents[$curPid] } else { break }
}

$sesion = (Get-Process -Id $PID).SessionId
$vram = Get-VramPorProceso
$fgPid = [VramOpt.Win32]::GetForegroundPid()

# Build skip list for safe RAM trim (protect OS, anti-cheats, ancestors, foreground app, and active games)
$skipRamPids = @{}
foreach ($k in $mios.Keys) { $skipRamPids[[int]$k] = 1 }
if ($fgPid -gt 0) { $skipRamPids[[int]$fgPid] = 1 }
foreach ($proc in (Get-Process -ErrorAction SilentlyContinue)) {
    try {
        if (Test-Protegido $proc ([double]$vram[$proc.Id])) {
            $skipRamPids[[int]$proc.Id] = 1
        }
    } catch {}
}

if ($SoloRam) {
    $ramBefore = [math]::Round([VramOpt.Win32]::GetRamUsedMb())
    if ($Simular) {
        Write-Host (T "Simulacion: recortaria memoria RAM dormida de apps en segundo plano sin cerrar nada." "Simulation: would safely trim dormant RAM from background apps without closing anything.") -ForegroundColor Cyan
        return
    }
    $trimmedCnt = Invoke-SafeRamTrim $skipRamPids
    Start-Sleep -Milliseconds 200
    $ramAfter = [math]::Round([VramOpt.Win32]::GetRamUsedMb())
    $ramFreed = [math]::Max(0, ($ramBefore - $ramAfter))
    Write-Host ((T "RAM segura optimizada ({0} procesos recortados sin cerrarse): {1} MB -> {2} MB (liberados {3} MB)." "Safe RAM trim complete ({0} processes trimmed without closing): {1} MB -> {2} MB (freed {3} MB).") -f $trimmedCnt, $ramBefore, $ramAfter, $ramFreed) -ForegroundColor Green
    return
}

$todos = @(Get-Process | Where-Object { $_.SessionId -eq $sesion -and -not $mios.ContainsKey($_.Id) -and -not (Test-Protegido $_ ([double]$vram[$_.Id])) })

$modoGui = $SoloAjustes -or $PSBoundParameters.ContainsKey('CerrarCsv')
if ($SoloAjustes) {
    $objetivo = @()
} elseif ($modoGui) {
    $elegidos = @($CerrarCsv -split ',' | ForEach-Object { $_.Trim() } | Where-Object { $_ -ne '' -and $_ -ne '__NINGUNO__' })
    $objetivo = @($todos | Where-Object {
        ($elegidos -contains $_.ProcessName) -or
        ($_.ProcessName -eq 'msedgewebview2' -and $wvOwners.ContainsKey([int]$_.Id) -and ($elegidos -contains $wvOwners[[int]$_.Id]))
    })
} else {
    # CLI safe default: only close lightweight background clutter, never heavy user apps (>= 250 MB RAM or >= 150 MB VRAM)
    $conVram = @($todos | Where-Object {
        $v = [double]$vram[$_.Id]
        $r = ($_.PrivateMemorySize64 / 1MB)
        ($v -ge 10 -and $v -lt 150 -and $r -lt 250 -and ($mantenerAuto -notcontains $_.ProcessName))
    } | ForEach-Object { $_.ProcessName } | Sort-Object -Unique)
    $objetivo = @($todos | Where-Object {
        $v = [double]$vram[$_.Id]
        $r = ($_.PrivateMemorySize64 / 1MB)
        ($v -lt 150 -and $r -lt 250) -and ($cerrar -contains $_.ProcessName -or $conVram -contains $_.ProcessName) -and ($mantenerAuto -notcontains $_.ProcessName)
    })
}

$ramAntes = [math]::Round([VramOpt.Win32]::GetRamUsedMb())
$antes = Show-Vram (T 'Antes' 'Before')
Write-Host (T "Se cerraran (solo apps marcadas):" "Will be closed (selected apps only):")
if (-not $objetivo) { Write-Host (T "   (ningun programa marcado)" "   (no programs selected)") }
$resumen = @()
foreach ($p in $objetivo) {
    $n = $p.ProcessName
    if ($n -eq 'msedgewebview2' -and $wvOwners.ContainsKey([int]$p.Id)) { $n = "$($wvOwners[[int]$p.Id]) (WebView2)" }
    $resumen += [pscustomobject]@{ Nombre = $n; MB = [double]$vram[$p.Id] }
}
$resumen | Group-Object Nombre | ForEach-Object {
    $mb = [math]::Round(($_.Group | Measure-Object MB -Sum).Sum)
    Write-Host ("   {0,5} MB VRAM  {1}" -f $mb, $_.Name)
}

if ($saltarWindows) {
    Write-Host (T "Windows ya estaba ligero en esta sesion -> sin pantalla negra." "Windows is already optimized in this session -> no black screen.") -ForegroundColor Cyan
} else {
    Write-Host (T "Ajustes de tu cuenta Windows (HKCU): sin transparencias, sin animaciones, sin capturas en segundo plano y fondo negro temporal." "Your Windows user tweaks (HKCU): transparency OFF, animations OFF, background capture OFF, temporary black wallpaper.")
}

if ($Simular) {
    Write-Host (T "`nSimulacion: no se ha cambiado ni cerrado nada." "`nSimulation: nothing changed or closed.") -ForegroundColor Cyan
    return
}

# Even when cached and no apps selected, run safe RAM working-set trim!
if ($saltarWindows -and (-not $objetivo)) {
    $trimmedCnt = Invoke-SafeRamTrim $skipRamPids
    Write-EstadoSesion -optimizado $true -bootId $bootId -SoloApps
    Start-Sleep -Milliseconds 200
    $ramDespues = [math]::Round([VramOpt.Win32]::GetRamUsedMb())
    $ramLib = [math]::Max(0, ($ramAntes - $ramDespues))
    Write-Host ((T "`nWindows ya optimizado y sin apps que cerrar. RAM dormida recortada ({0} procesos): {1} MB -> {2} MB (liberados {3} MB)." "`nWindows already optimized and no apps to close. Safe RAM trimmed ({0} processes): {1} MB -> {2} MB (freed {3} MB).") -f $trimmedCnt, $ramAntes, $ramDespues, $ramLib) -ForegroundColor Green
    return
}

$requiereReinicioExplorer = $false
if (-not $saltarWindows) {
    foreach ($e in $REG) {
        if ($null -ne $e.opt -and ($ForzarWindows -or -not (Test-RegEquals $e $e.opt))) {
            try {
                Set-Reg $e.k $e.n $e.t $e.opt
                if ($e.n -in 'EnableTransparency', 'VisualFXSetting', 'TaskbarAnimations', 'EnableAeroPeek', 'ShowStartupPanel') {
                    $requiereReinicioExplorer = $true
                }
            } catch {
                Write-Host ((T "   aviso (registro {0}): {1}" "   warning (registry {0}): {1}") -f $e.n, $_.Exception.Message) -ForegroundColor Yellow
            }
        }
    }

    $off = [ordered]@{}; foreach ($k in $SPI.Keys) { $off[$k] = 0 }; $off['DragFullWindows'] = 0; $off['MinAnimate'] = 0
    try { Set-Efectos $off } catch { Write-Host ((T "   aviso (efectos): {0}" "   warning (effects): {0}") -f $_.Exception.Message) -ForegroundColor Yellow }

    $wpActual = (Get-ItemProperty 'HKCU:\Control Panel\Desktop' -Name WallPaper -ErrorAction SilentlyContinue).WallPaper
    if ($ForzarWindows -or -not [string]::IsNullOrEmpty([string]$wpActual)) {
        try { Set-Fondo ''; $requiereReinicioExplorer = $true }
        catch { Write-Host ((T "   aviso (fondo): {0}" "   warning (wallpaper): {0}") -f $_.Exception.Message) -ForegroundColor Yellow }
    }
    try { Send-CambioAjustes } catch { Write-Host ((T "   aviso (refresco): {0}" "   warning (refresh): {0}") -f $_.Exception.Message) -ForegroundColor Yellow }
}

if ($objetivo) {
    foreach ($p in $objetivo) { try { [void]$p.CloseMainWindow() } catch {} }
    # Wait up to 2.5s, exiting early as soon as all graceful exits complete.
    for ($i = 0; $i -lt 10; $i++) {
        $alive = $false
        foreach ($p in $objetivo) {
            try { $p.Refresh(); if (-not $p.HasExited) { $alive = $true; break } } catch {}
        }
        if (-not $alive) { break }
        Start-Sleep -Milliseconds 250
    }
    foreach ($p in $objetivo) {
        try { $p.Refresh(); if (-not $p.HasExited) { Stop-Process -Id $p.Id -Force -ErrorAction Stop } }
        catch {
            if (Get-Process -Id $p.Id -ErrorAction SilentlyContinue) {
                Write-Host ((T "   no se pudo cerrar {0} (¿ejecutado como administrador?)" "   could not close {0} (running as Administrator?)") -f $p.ProcessName) -ForegroundColor Yellow
            }
        }
    }
}

if ((-not $saltarWindows) -and ($requiereReinicioExplorer -or $ForzarWindows)) {
    Restart-Explorador
}

$trimmedAfter = Invoke-SafeRamTrim $skipRamPids
Write-EstadoSesion -optimizado $true -bootId $bootId -SoloApps:$saltarWindows

if ($objetivo) { Start-Sleep -Milliseconds 250 } else { Start-Sleep -Milliseconds 150 }
$despues = Show-Vram (T 'Despues' 'After')
$liberado = [math]::Max(0, ($antes - $despues))
$ramDespues = [math]::Round([VramOpt.Win32]::GetRamUsedMb())
$ramLib = [math]::Max(0, ($ramAntes - $ramDespues))
Write-Host ((T "VRAM antes: {0} MB -> despues: {1} MB (liberados {2} MB)." "VRAM before: {0} MB -> after: {1} MB (freed {2} MB).") -f $antes, $despues, $liberado) -ForegroundColor Green
Write-Host ((T "RAM antes: {0} MB -> despues: {1} MB (liberados {2} MB · {3} procesos recortados sin cerrar)." "RAM before: {0} MB -> after: {1} MB (freed {2} MB · {3} processes trimmed safely).") -f $ramAntes, $ramDespues, $ramLib, $trimmedAfter) -ForegroundColor Cyan
