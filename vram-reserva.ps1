<#
.SYNOPSIS
  Ajuste dinamico y 100% reversible de la reserva VRAM de Windows (dxgmms2.sys).
  Adapta automaticamente los porcentajes al tamano real de VRAM (2 GB, 4 GB, 6 GB, 8 GB, 12-16+ GB).
  Disenado de forma modular para integrarse en VRAM Optimizer (BramanRAM).
  Consumo durante el juego: 0% CPU / 0 MB RAM (sin procesos en segundo plano).
#>
[CmdletBinding()]
param(
    [string]$Action = "",
    [int]$Frag = -1,
    [int]$Cap = -1,
    [int]$SimulateTotalMB = 0,
    [switch]$Silent
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$script:RegPath   = "HKLM:\SYSTEM\CurrentControlSet\Control\GraphicsDrivers\MemoryManager"
$script:ValFrag   = "VideoMemoryFragmentationBuffer"
$script:ValCap    = "ProcessBudgetCapBuffer"
$script:ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$script:LogDir    = Join-Path $script:ScriptDir "logs"
$script:LogPath   = Join-Path $script:LogDir "vram-reserva.log"
$script:VodkaLog  = Join-Path $env:APPDATA "app.skuza.vodka\logs\launcher.log"

function Initialize-DxgiReader {
    if ("VramDxgiHelper.DxgiProbe" -as [type]) { return }
    $src = @'
using System;
using System.Runtime.InteropServices;

namespace VramDxgiHelper {
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct DXGI_ADAPTER_DESC1 {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string Description;
        public uint VendorId;
        public uint DeviceId;
        public uint SubSysId;
        public uint Revision;
        public UIntPtr DedicatedVideoMemory;
        public UIntPtr DedicatedSystemMemory;
        public UIntPtr SharedSystemMemory;
        public long AdapterLuid;
        public uint Flags;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct DXGI_QUERY_VIDEO_MEMORY_INFO {
        public ulong Budget;
        public ulong CurrentUsage;
        public ulong AvailableForReservation;
        public ulong CurrentReservation;
    }

    public static class DxgiProbe {
        [DllImport("dxgi.dll")]
        private static extern int CreateDXGIFactory1(ref Guid riid, out IntPtr ppFactory);

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int EnumAdapters1Del(IntPtr factory, uint index, out IntPtr adapter);

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int GetDesc1Del(IntPtr adapter, out DXGI_ADAPTER_DESC1 desc);

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int QueryInfoDel(IntPtr adapter3, uint nodeIndex, uint group, out DXGI_QUERY_VIDEO_MEMORY_INFO info);

        public static string QueryPrimaryAdapter() {
            Guid iidFactory1 = new Guid("770aae78-f26f-4dba-a829-253c83d1b387");
            Guid iidAdapter3 = new Guid("645967A4-1392-4310-A798-8053CE3E93FD");
            IntPtr factory = IntPtr.Zero;
            int hr = CreateDXGIFactory1(ref iidFactory1, out factory);
            if (hr != 0 || factory == IntPtr.Zero) return "ERR:CreateDXGIFactory1=" + hr;

            try {
                IntPtr vtblF = Marshal.ReadIntPtr(factory);
                var enumAdapters1 = Marshal.GetDelegateForFunctionPointer<EnumAdapters1Del>(
                    Marshal.ReadIntPtr(vtblF, 12 * IntPtr.Size));

                for (uint i = 0; ; i++) {
                    IntPtr adapter = IntPtr.Zero;
                    if (enumAdapters1(factory, i, out adapter) != 0 || adapter == IntPtr.Zero) break;
                    try {
                        IntPtr vtblA = Marshal.ReadIntPtr(adapter);
                        var getDesc1 = Marshal.GetDelegateForFunctionPointer<GetDesc1Del>(
                            Marshal.ReadIntPtr(vtblA, 10 * IntPtr.Size));
                        DXGI_ADAPTER_DESC1 desc;
                        if (getDesc1(adapter, out desc) != 0) continue;
                        if ((desc.Flags & 2u) != 0) continue;

                        IntPtr adapter3 = IntPtr.Zero;
                        if (Marshal.QueryInterface(adapter, ref iidAdapter3, out adapter3) == 0 && adapter3 != IntPtr.Zero) {
                            try {
                                IntPtr vtbl3 = Marshal.ReadIntPtr(adapter3);
                                var queryInfo = Marshal.GetDelegateForFunctionPointer<QueryInfoDel>(
                                    Marshal.ReadIntPtr(vtbl3, 14 * IntPtr.Size));
                                DXGI_QUERY_VIDEO_MEMORY_INFO localInfo;
                                if (queryInfo(adapter3, 0, 0, out localInfo) == 0) {
                                    ulong dedMb = (ulong)desc.DedicatedVideoMemory / (1024UL * 1024UL);
                                    ulong budMb = localInfo.Budget / (1024UL * 1024UL);
                                    ulong useMb = localInfo.CurrentUsage / (1024UL * 1024UL);
                                    return string.Format("{0}|{1}|{2}|{3}", desc.Description.Trim(), dedMb, budMb, useMb);
                                }
                            } finally {
                                Marshal.Release(adapter3);
                            }
                        }
                    } finally {
                        Marshal.Release(adapter);
                    }
                }
            } finally {
                Marshal.Release(factory);
            }
            return "ERR:NoAdapter";
        }
    }
}
'@
    Add-Type -TypeDefinition $src -Language CSharp | Out-Null
}

function Get-DxgiVramBudget {
    <#
    .SYNOPSIS
      Consulta en vivo a Windows DXGI (IDXGIAdapter3::QueryVideoMemoryInfo) el presupuesto real.
    #>
    Initialize-DxgiReader
    $raw = [VramDxgiHelper.DxgiProbe]::QueryPrimaryAdapter()
    if ($raw -like "ERR:*") {
        return [PSCustomObject]@{ Ok = $false; Error = $raw; Name = "Desconocida"; DedicatedMB = 0; BudgetMB = 0; UsageMB = 0 }
    }
    $parts = $raw -split "\|"
    return [PSCustomObject]@{
        Ok          = $true
        Name        = $parts[0]
        DedicatedMB = [int]$parts[1]
        BudgetMB    = [int]$parts[2]
        UsageMB     = [int]$parts[3]
    }
}

function Get-EstimatedReserveAndBudget {
    param([int]$TotalMB, [int]$FragPct, [int]$CapPct)
    if ($TotalMB -le 0) {
        return [PSCustomObject]@{ FragMB = 0; CapMB = 0; TotalReserveMB = 0; BudgetMB = 0 }
    }
    $fragRes = [Math]::Min([int][Math]::Round($TotalMB * ($FragPct / 100.0)), 512)
    $capRes  = [Math]::Min([int][Math]::Round($TotalMB * ($CapPct  / 100.0)), 256)
    $res     = $fragRes + $capRes
    return [PSCustomObject]@{
        FragMB         = $fragRes
        CapMB          = $capRes
        TotalReserveMB = $res
        BudgetMB       = ($TotalMB - $res)
    }
}

function Get-GpuVramProfile {
    <#
    .SYNOPSIS
      Calcula niveles dinamicos adaptados a la capacidad real de VRAM (2 GB, 4 GB, 6 GB, 8 GB, 12+ GB),
      respetando los topes de Windows (512 MB / 256 MB) y garantizando un suelo minimo seguro para DWM.
    #>
    param([Parameter(Mandatory)][int]$TotalMB)

    $def = Get-EstimatedReserveAndBudget -TotalMB $TotalMB -FragPct 10 -CapPct 5

    if ($TotalMB -le 2600) {
        $tierName = "2 GB (Muy limitada)"
        $advice   = "Windows reserva poco (~$($def.TotalReserveMB) MB). Solo recomendable nivel Conservador."
        $minSafeReserveMB = 200
    } elseif ($TotalMB -le 4700) {
        $tierName = "4 GB (Ajustada)"
        $advice   = "Gran mejora esperada (~+250 a +380 MB extra). Ideal: Equilibrado."
        $minSafeReserveMB = 235
    } elseif ($TotalMB -le 6800) {
        $tierName = "6 GB (Media-ajustada)"
        $advice   = "Muy util en juegos exigentes (~+290 a +520 MB extra). Ideal: Equilibrado."
        $minSafeReserveMB = 235
    } elseif ($TotalMB -le 9200) {
        $tierName = "8 GB (Estandar)"
        $advice   = "Aporta ~+200 a +450 MB si vas justo de VRAM. Ideal: Conservador o Equilibrado."
        $minSafeReserveMB = 260
    } else {
        $tierName = "12+ GB (Sobrada)"
        $advice   = "Tu GPU ya tiene mucha VRAM; la reserva fija de Windows ($($def.TotalReserveMB) MB) apenas afecta."
        $minSafeReserveMB = 300
    }

    # Calculo inverso de porcentajes para conseguir recortes reales incluso con los topes de 512/256 MB
    $targets = @(
        @{ Id = "0"; Label = "Fabrica Windows (Original)"; Reduction = 0.00; Tag = "Seguro" },
        @{ Id = "1"; Label = "Conservador (-25% reserva)"; Reduction = 0.25; Tag = "Muy estable" },
        @{ Id = "2"; Label = "Equilibrado (-50% reserva)"; Reduction = 0.50; Tag = "Recomendado" },
        @{ Id = "3"; Label = "Agresivo    (-70% reserva)"; Reduction = 0.70; Tag = "Limite prueba" }
    )

    $levels = foreach ($t in $targets) {
        if ($t.Id -eq "0") {
            [PSCustomObject]@{
                Id         = "0"
                Label      = $t.Label
                Tag        = $t.Tag
                FragPct    = $null
                CapPct     = $null
                FragDisp   = 10
                CapDisp    = 5
                ReserveMB  = $def.TotalReserveMB
                BudgetMB   = $def.BudgetMB
                GainMB     = 0
            }
        } else {
            $wantFragMB = $def.FragMB * (1.0 - $t.Reduction)
            $wantCapMB  = $def.CapMB  * (1.0 - $t.Reduction)

            # Evitar bajar por debajo del suelo minimo seguro para DWM/fragmentacion
            $scale = 1.0
            if (($wantFragMB + $wantCapMB) -lt $minSafeReserveMB -and ($wantFragMB + $wantCapMB) -gt 0) {
                $scale = $minSafeReserveMB / ($wantFragMB + $wantCapMB)
            }
            $wantFragMB = [Math]::Min($def.FragMB, $wantFragMB * $scale)
            $wantCapMB  = [Math]::Min($def.CapMB,  $wantCapMB  * $scale)

            $fPct = [Math]::Max(1, [Math]::Min(10, [int][Math]::Round(($wantFragMB * 100.0) / $TotalMB)))
            $cPct = [Math]::Max(1, [Math]::Min(5,  [int][Math]::Round(($wantCapMB  * 100.0) / $TotalMB)))
            $est  = Get-EstimatedReserveAndBudget -TotalMB $TotalMB -FragPct $fPct -CapPct $cPct
            [PSCustomObject]@{
                Id         = $t.Id
                Label      = $t.Label
                Tag        = $t.Tag
                FragPct    = $fPct
                CapPct     = $cPct
                FragDisp   = $fPct
                CapDisp    = $cPct
                ReserveMB  = $est.TotalReserveMB
                BudgetMB   = $est.BudgetMB
                GainMB     = ($est.BudgetMB - $def.BudgetMB)
            }
        }
    }

    return [PSCustomObject]@{
        TotalMB          = $TotalMB
        TierName         = $tierName
        Advice           = $advice
        DefaultReserveMB = $def.TotalReserveMB
        DefaultBudgetMB  = $def.BudgetMB
        MinSafeReserveMB = $minSafeReserveMB
        Levels           = @($levels)
    }
}

function Get-VramReserveConfig {
    $frag = $null
    $cap  = $null
    $exists = Test-Path -LiteralPath $script:RegPath
    if ($exists) {
        $props = Get-ItemProperty -LiteralPath $script:RegPath -ErrorAction SilentlyContinue
        if ($null -ne $props.PSObject.Properties[$script:ValFrag]) { $frag = [int]$props.($script:ValFrag) }
        if ($null -ne $props.PSObject.Properties[$script:ValCap])  { $cap  = [int]$props.($script:ValCap) }
    }
    $isDefault = ($null -eq $frag -and $null -eq $cap)
    return [PSCustomObject]@{
        KeyExists = $exists
        FragPct   = $frag
        CapPct    = $cap
        IsDefault = $isDefault
    }
}

function Test-IsAdmin {
    $id = [Security.Principal.WindowsIdentity]::GetCurrent()
    $p  = [Security.Principal.WindowsPrincipal]::new($id)
    return $p.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
}

function Invoke-ElevatedAction {
    param([string]$ArgLine)
    $exe = (Get-Process -Id $PID).Path
    $scriptFile = $PSCommandPath
    $fullArgs = "-NoProfile -ExecutionPolicy Bypass -File `"$scriptFile`" $ArgLine"
    $proc = Start-Process -FilePath $exe -ArgumentList $fullArgs -Verb RunAs -Wait -PassThru
    return $proc.ExitCode
}

function Write-CompactVramLog {
    param([string]$EventName, [string]$Details)
    if (-not (Test-Path -LiteralPath $script:LogDir)) {
        New-Item -ItemType Directory -Path $script:LogDir -Force | Out-Null
    }
    $ts = Get-Date -Format "yyyy-MM-dd HH:mm:ss"
    Add-Content -LiteralPath $script:LogPath -Value "[$ts] $EventName | $Details" -Encoding UTF8
}

function Set-VramReserveConfig {
    param(
        [Parameter(Mandatory)][ValidateRange(0,10)][int]$FragPct,
        [Parameter(Mandatory)][ValidateRange(0,5)][int]$CapPct
    )
    if (-not (Test-IsAdmin)) {
        $code = Invoke-ElevatedAction "-Action apply -Frag $FragPct -Cap $CapPct -Silent"
        if ($code -ne 0) { throw "No se concedieron permisos de administrador (codigo $code)." }
        return
    }
    if (-not (Test-Path -LiteralPath $script:RegPath)) {
        New-Item -Path $script:RegPath -Force | Out-Null
    }
    New-ItemProperty -LiteralPath $script:RegPath -Name $script:ValFrag -Value $FragPct -PropertyType DWord -Force | Out-Null
    New-ItemProperty -LiteralPath $script:RegPath -Name $script:ValCap  -Value $CapPct  -PropertyType DWord -Force | Out-Null

    $dxgi = Get-DxgiVramBudget
    $est  = Get-EstimatedReserveAndBudget -TotalMB $dxgi.DedicatedMB -FragPct $FragPct -CapPct $CapPct
    Write-CompactVramLog "APPLY" "Frag=${FragPct}% Cap=${CapPct}% | DXGI_actual=$($dxgi.BudgetMB)MB | Est_tras_reinicio=$($est.BudgetMB)MB"
}

function Reset-VramReserveConfig {
    if (-not (Test-IsAdmin)) {
        $code = Invoke-ElevatedAction "-Action reset -Silent"
        if ($code -ne 0) { throw "No se concedieron permisos de administrador (codigo $code)." }
        return
    }
    if (Test-Path -LiteralPath $script:RegPath) {
        foreach ($name in @($script:ValFrag, $script:ValCap)) {
            if ($null -ne (Get-ItemProperty -LiteralPath $script:RegPath -Name $name -ErrorAction SilentlyContinue)) {
                Remove-ItemProperty -LiteralPath $script:RegPath -Name $name -Force
            }
        }
        $left = @((Get-Item -LiteralPath $script:RegPath).Property)
        if ($left.Count -eq 0) {
            Remove-Item -LiteralPath $script:RegPath -Force
        }
    }
    $dxgi = Get-DxgiVramBudget
    Write-CompactVramLog "RESET" "Fabrica restaurada (10%/5%) | DXGI_actual=$($dxgi.BudgetMB)MB"
}

function Get-TailLinesFast {
    param([string]$Path, [int]$MaxBytes = 655360)
    if (-not (Test-Path -LiteralPath $Path)) { return @() }
    $fs = [System.IO.File]::Open($Path, [System.IO.FileMode]::Open, [System.IO.FileAccess]::Read, [System.IO.FileShare]::ReadWrite)
    try {
        $start = [Math]::Max(0L, $fs.Length - [long]$MaxBytes)
        $null = $fs.Seek($start, [System.IO.SeekOrigin]::Begin)
        $sr = New-Object System.IO.StreamReader($fs, [System.Text.Encoding]::UTF8, $true)
        $lines = @($sr.ReadToEnd() -split "`r?`n")
        if ($start -gt 0 -and $lines.Count -gt 1) { return @($lines[1..($lines.Count - 1)]) }
        return $lines
    } finally {
        $fs.Close()
    }
}

function Invoke-VramAuditLog {
    $dxgi = Get-DxgiVramBudget
    $cfg  = Get-VramReserveConfig

    $since = (Get-Date).AddHours(-2)
    $winErrors = @()
    try {
        $evts = @(Get-WinEvent -FilterHashtable @{
            LogName   = 'System'
            Level     = 1,2,3
            StartTime = $since
        } -MaxEvents 40 -ErrorAction SilentlyContinue | Where-Object {
            $_.ProviderName -match 'Display|nvlddmkm|dwm|DXGI|Kernel-Power' -or $_.Id -eq 4101
        } | Select-Object -First 5)
        foreach ($e in $evts) {
            $winErrors += "$($e.TimeCreated.ToString('HH:mm')):$($e.ProviderName)#$($e.Id)"
        }
    } catch { }
    $errText = if (@($winErrors).Count -gt 0) { $winErrors -join ";" } else { "0 errores GPU/TDR" }

    $vodkaInfo = "sin sesion reciente"
    $tail = @(Get-TailLinesFast -Path $script:VodkaLog -MaxBytes 655360)
    if ($tail.Count -gt 0) {
        $lastCard = $tail | Where-Object { $_ -match "card memory summary" } | Select-Object -Last 1
        $lastFps  = @($tail | Where-Object { $_ -match "INFO larp_gpu::host: [0-9]+\.[0-9]+ fps" } | Select-Object -Last 10)
        $resHitch = @($tail | Where-Object { $_ -match "residency_ms=([1-9][0-9]*\.[0-9]+)" }).Count
        $fpsAvg = "-"
        if ($lastFps.Count -gt 0) {
            $vals = @($lastFps | ForEach-Object { if ($_ -match "([0-9]+\.[0-9]+) fps") { [double]$Matches[1] } })
            if ($vals.Count -gt 0) { $fpsAvg = "{0:N1}" -f (($vals | Measure-Object -Average).Average) }
        }
        if ($lastCard -and $lastCard -match "card_mb=(\d+) budget_mb=(\d+) target_mb=(\d+).*min_headroom_mb=([\-0-9]+).*level=(\d+)") {
            $vodkaInfo = "VODKA_budget=$($Matches[2])MB usado=$($Matches[1])MB margen_min=$($Matches[4])MB lvl=$($Matches[5]) fps_rec=$fpsAvg res_hitches=$resHitch"
        }
    }

    $regStr = if ($cfg.IsDefault) { "Fabrica(10%/5%)" } else { "Custom($($cfg.FragPct)%/$($cfg.CapPct)%)" }
    $summary = "$regStr | DXGI=$($dxgi.BudgetMB)/$($dxgi.DedicatedMB)MB | Win=$errText | $vodkaInfo"
    Write-CompactVramLog "AUDIT" $summary
    return [PSCustomObject]@{
        RegState   = $regStr
        Dxgi       = $dxgi
        WinEvents  = $errText
        VodkaStats = $vodkaInfo
        Summary    = $summary
    }
}

# --- Modos CLI (integracion / pruebas) ---
if ($SimulateTotalMB -gt 0) {
    $prof = Get-GpuVramProfile -TotalMB $SimulateTotalMB
    Write-Host "Simulacion $($prof.TotalMB) MB [$($prof.TierName)] - $($prof.Advice)"
    $prof.Levels | Format-Table Id, Label, FragDisp, CapDisp, ReserveMB, BudgetMB, GainMB -AutoSize
    exit 0
}
if ($Action -eq "apply") {
    Set-VramReserveConfig -FragPct $Frag -CapPct $Cap
    exit 0
}
if ($Action -eq "reset") {
    Reset-VramReserveConfig
    exit 0
}
if ($Action -eq "audit") {
    $res = Invoke-VramAuditLog
    if (-not $Silent) { Write-Host $res.Summary }
    exit 0
}

# --- Menu CMD Sencillo y Dinamico ---
while ($true) {
    Clear-Host
    $dxgi = Get-DxgiVramBudget
    $cfg  = Get-VramReserveConfig
    $prof = Get-GpuVramProfile -TotalMB $dxgi.DedicatedMB

    Write-Host "========================================================================" -ForegroundColor DarkCyan
    Write-Host "  OPTIMIZADOR DE RESERVA VRAM WINDOWS - DINAMICO POR GPU (REVERSIBLE)" -ForegroundColor Cyan
    Write-Host "========================================================================" -ForegroundColor DarkCyan
    Write-Host ("  GPU detectada : {0} ({1} MB -> {2})" -f $dxgi.Name, $dxgi.DedicatedMB, $prof.TierName)
    Write-Host ("  DXGI en vivo  : {0} MB disponibles para juegos ({1:N2} GB) | Uso: {2} MB" -f $dxgi.BudgetMB, ($dxgi.BudgetMB / 1024.0), $dxgi.UsageMB) -ForegroundColor Yellow
    if ($cfg.IsDefault) {
        Write-Host ("  Estado actual : FABRICA DE WINDOWS (reserva {0} MB)" -f $prof.DefaultReserveMB) -ForegroundColor Green
    } else {
        $estNow = Get-EstimatedReserveAndBudget -TotalMB $dxgi.DedicatedMB -FragPct $cfg.FragPct -CapPct $cfg.CapPct
        Write-Host ("  Estado actual : CUSTOM (Frag={0}% / Tope={1}% -> est. {2} MB tras reiniciar)" -f $cfg.FragPct, $cfg.CapPct, $estNow.BudgetMB) -ForegroundColor Magenta
    }
    Write-Host ("  Consejo GPU   : {0}" -f $prof.Advice) -ForegroundColor Gray
    Write-Host "  Coste jugando : 0% CPU / 0 MB RAM (sin procesos en segundo plano)" -ForegroundColor DarkGray
    Write-Host "------------------------------------------------------------------------"
    foreach ($lv in $prof.Levels) {
        $gainTxt = if ($lv.GainMB -gt 0) { "+$($lv.GainMB) MB" } else { "base   " }
        Write-Host ("  [{0}] {1,-30} -> ~{2} MB ({3}) [{4}%/{5}%] {6}" -f $lv.Id, $lv.Label, $lv.BudgetMB, $gainTxt, $lv.FragDisp, $lv.CapDisp, $lv.Tag)
    }
    Write-Host "  [4] Modo experto (poner % manuales)"
    Write-Host "  [V] Comprobar estabilidad + DXGI + VODKA y guardar 1 linea en el log" -ForegroundColor Cyan
    Write-Host "  [L] Ver historial (vram-reserva.log)"
    Write-Host "  [R] Revertir todo a fabrica de Windows" -ForegroundColor Green
    Write-Host "  [S] Salir"
    Write-Host "------------------------------------------------------------------------"

    $choice = (Read-Host "  Elige una opcion").Trim().ToUpperInvariant()
    switch ($choice) {
        { $_ -in @("0","R") } {
            try {
                Reset-VramReserveConfig
                Write-Host "`n  [OK] Registro restaurado a fabrica. Reinicia el PC para aplicar." -ForegroundColor Green
            } catch { Write-Host "`n  [ERROR] $_" -ForegroundColor Red }
            Pause
        }
        { $_ -in @("1","2","3") } {
            $lv = $prof.Levels | Where-Object { $_.Id -eq $choice } | Select-Object -First 1
            try {
                Set-VramReserveConfig -FragPct $lv.FragPct -CapPct $lv.CapPct
                Write-Host ("`n  [OK] Aplicado {0} ({1}% / {2}% -> ~{3} MB estimados, +{4} MB)." -f $lv.Label, $lv.FragPct, $lv.CapPct, $lv.BudgetMB, $lv.GainMB) -ForegroundColor Green
                Write-Host "  RECUERDA: Reinicia Windows para que el nuevo tope aparezca en DXGI y VODKA." -ForegroundColor Yellow
            } catch { Write-Host "`n  [ERROR] $_" -ForegroundColor Red }
            Pause
        }
        "4" {
            try {
                $fIn = [int](Read-Host "  % Fragmentacion (defecto=10, rango 0-10)")
                $cIn = [int](Read-Host "  % Tope procesos (defecto=5, rango 0-5)")
                Set-VramReserveConfig -FragPct $fIn -CapPct $cIn
                $est = Get-EstimatedReserveAndBudget -TotalMB $dxgi.DedicatedMB -FragPct $fIn -CapPct $cIn
                Write-Host ("`n  [OK] Aplicado Frag={0}% Cap={1}% (~{2} MB tras reiniciar)." -f $fIn, $cIn, $est.BudgetMB) -ForegroundColor Green
            } catch { Write-Host "`n  [ERROR] $_" -ForegroundColor Red }
            Pause
        }
        "V" {
            Write-Host "`n  Consultando DXGI, errores Windows y ultima sesion VODKA..."
            $a = Invoke-VramAuditLog
            Write-Host "  Estado Registro : $($a.RegState)"
            Write-Host "  DXGI en vivo    : $($a.Dxgi.BudgetMB) MB / $($a.Dxgi.DedicatedMB) MB"
            Write-Host "  Windows Display : $($a.WinEvents)"
            Write-Host "  VODKA sesion    : $($a.VodkaStats)"
            Write-Host "  [OK] Guardado en $($script:LogPath)" -ForegroundColor Green
            Pause
        }
        "L" {
            Write-Host ""
            if (Test-Path -LiteralPath $script:LogPath) {
                Get-Content -LiteralPath $script:LogPath -Tail 20 | ForEach-Object { Write-Host "  $_" }
            } else {
                Write-Host "  Aun no hay registros en $($script:LogPath)"
            }
            Write-Host ""
            Pause
        }
        "S" { break }
    }
    if ($choice -eq "S") { break }
}
