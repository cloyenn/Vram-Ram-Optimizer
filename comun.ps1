# Shared helpers for VRAM Optimizer by cloyen_ (optimizar.ps1 / restaurar.ps1).
$fotoFile    = Join-Path $PSScriptRoot 'ajustes-originales.json'
$fondoBase   = Join-Path $PSScriptRoot 'fondo-original'
$sesionFile  = Join-Path $PSScriptRoot 'estado-sesion.json'

$script:IsEs = ([System.Globalization.CultureInfo]::CurrentUICulture.TwoLetterISOLanguageName -eq 'es')
function T([string]$es, [string]$en) { if ($script:IsEs) { return $es } return $en }

if (-not ('VramOpt.Pdh' -as [type])) {
    Add-Type -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace VramOpt {
    public static class Win32 {
        [DllImport("user32.dll", EntryPoint="SystemParametersInfoW")] public static extern bool SpiGet(uint a, uint u, ref int pv, uint f);
        [DllImport("user32.dll", EntryPoint="SystemParametersInfoW")] public static extern bool SpiPtr(uint a, uint u, IntPtr pv, uint f);
        [DllImport("user32.dll", EntryPoint="SystemParametersInfoW")] public static extern bool SpiArr(uint a, uint u, int[] pv, uint f);
        [DllImport("user32.dll", EntryPoint="SystemParametersInfoW", CharSet=CharSet.Unicode)] public static extern bool SpiStr(uint a, uint u, string pv, uint f);
        [DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern IntPtr SendMessageTimeout(IntPtr h, uint m, UIntPtr w, string l, uint f, uint t, out UIntPtr r);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);
        [DllImport("kernel32.dll", SetLastError=true)] public static extern IntPtr OpenProcess(uint dwDesiredAccess, bool bInheritHandle, int dwProcessId);
        [DllImport("kernel32.dll", SetLastError=true)] public static extern bool CloseHandle(IntPtr hObject);
        [DllImport("kernel32.dll", SetLastError=true)] public static extern bool SetProcessWorkingSetSizeEx(IntPtr hProcess, IntPtr dwMinimumWorkingSetSize, IntPtr dwMaximumWorkingSetSize, uint Flags);
        [DllImport("kernel32.dll", SetLastError=true)] public static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);

        [StructLayout(LayoutKind.Sequential)]
        public struct MEMORYSTATUSEX {
            public uint dwLength;
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual;
        }

        public static int GetForegroundPid() {
            try {
                IntPtr hw = GetForegroundWindow();
                if (hw == IntPtr.Zero) return 0;
                uint pid = 0;
                GetWindowThreadProcessId(hw, out pid);
                return (int)pid;
            } catch { return 0; }
        }

        public static double GetRamUsedMb() {
            try {
                var ms = new MEMORYSTATUSEX();
                ms.dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX));
                if (GlobalMemoryStatusEx(ref ms)) {
                    return (ms.ullTotalPhys - ms.ullAvailPhys) / 1048576.0;
                }
            } catch {}
            return 0;
        }

        public static double GetRamTotalMb() {
            try {
                var ms = new MEMORYSTATUSEX();
                ms.dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX));
                if (GlobalMemoryStatusEx(ref ms)) {
                    return ms.ullTotalPhys / 1048576.0;
                }
            } catch {}
            return 0;
        }

        public static bool TrimProcessWorkingSet(int pid) {
            IntPtr h = OpenProcess(0x1100, false, pid); // PROCESS_QUERY_LIMITED_INFORMATION | PROCESS_SET_QUOTA
            if (h == IntPtr.Zero) return false;
            try {
                return SetProcessWorkingSetSizeEx(h, new IntPtr(-1), new IntPtr(-1), 0);
            } finally {
                CloseHandle(h);
            }
        }
    }

    public static class Pdh {
        [DllImport("pdh.dll", CharSet = CharSet.Unicode)]
        private static extern int PdhOpenQuery(string dataSource, IntPtr userData, out IntPtr query);
        [DllImport("pdh.dll", CharSet = CharSet.Unicode)]
        private static extern int PdhAddEnglishCounter(IntPtr query, string fullCounterPath, IntPtr userData, out IntPtr counter);
        [DllImport("pdh.dll")]
        private static extern int PdhCollectQueryData(IntPtr query);
        [DllImport("pdh.dll", CharSet = CharSet.Unicode)]
        private static extern int PdhGetFormattedCounterArray(IntPtr counter, uint format, ref uint bufferSize, ref uint itemCount, IntPtr itemBuffer);
        [DllImport("pdh.dll")]
        private static extern int PdhCloseQuery(IntPtr query);

        [DllImport("dxgi.dll")]
        private static extern int CreateDXGIFactory1(ref Guid riid, out IntPtr ppFactory);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct PDH_FMT_COUNTERVALUE_ITEM {
            public IntPtr szName;
            public uint CStatus;
            public uint pad;
            public long longValue;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct DXGI_ADAPTER_DESC1 {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Description;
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

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int EnumAdapters1Del(IntPtr factory, uint index, out IntPtr adapter);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int GetDesc1Del(IntPtr adapter, out DXGI_ADAPTER_DESC1 desc);

        public static string GetPrimaryAdapterLuidTag() {
            long ded;
            return GetPrimaryAdapterInfo(out ded);
        }

        public static string GetPrimaryAdapterInfo(out long dedicatedMb) {
            dedicatedMb = 0;
            Guid iidFactory = new Guid("770aae78-f26f-4dba-a829-253c83d1b387");
            IntPtr factory;
            if (CreateDXGIFactory1(ref iidFactory, out factory) != 0) return "";
            try {
                IntPtr vtable = Marshal.ReadIntPtr(factory);
                var enumAdapters = (EnumAdapters1Del)Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(vtable, 12 * IntPtr.Size), typeof(EnumAdapters1Del));
                ulong bestScore = 0;
                ulong bestDed = 0;
                long bestLuid = 0;
                bool found = false;
                for (uint i = 0; ; i++) {
                    IntPtr adp;
                    if (enumAdapters(factory, i, out adp) != 0) break;
                    try {
                        IntPtr avt = Marshal.ReadIntPtr(adp);
                        var getDesc1 = (GetDesc1Del)Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(avt, 10 * IntPtr.Size), typeof(GetDesc1Del));
                        DXGI_ADAPTER_DESC1 d;
                        if (getDesc1(adp, out d) == 0 && (d.Flags & 2u) == 0) {
                            ulong ded = (ulong)d.DedicatedVideoMemory;
                            ulong sh = (ulong)d.SharedSystemMemory;
                            ulong score = ded > 0 ? ded : sh;
                            if (!found || score > bestScore) {
                                bestScore = score;
                                bestDed = ded;
                                bestLuid = d.AdapterLuid;
                                found = true;
                            }
                        }
                    } finally { Marshal.Release(adp); }
                }
                if (found) {
                    dedicatedMb = (long)(bestDed / 1048576UL);
                    int high = (int)(bestLuid >> 32);
                    uint low = (uint)(bestLuid & 0xFFFFFFFFL);
                    return string.Format("luid_0x{0:X8}_0x{1:X8}", high, low);
                }
            } catch {
            } finally {
                Marshal.Release(factory);
            }
            return "";
        }

        public static Dictionary<int, double> GetVramByPid() {
            var map = new Dictionary<int, double>();
            IntPtr q = IntPtr.Zero;
            IntPtr c = IntPtr.Zero;
            try {
                if (PdhOpenQuery(null, IntPtr.Zero, out q) != 0) return map;
                if (PdhAddEnglishCounter(q, "\\GPU Process Memory(*)\\Local Usage", IntPtr.Zero, out c) != 0) return map;
                if (PdhCollectQueryData(q) != 0) return map;
                uint sz = 0, cnt = 0;
                PdhGetFormattedCounterArray(c, 0x00000400, ref sz, ref cnt, IntPtr.Zero);
                if (sz == 0 || cnt == 0) return map;
                IntPtr mem = Marshal.AllocHGlobal((int)sz);
                try {
                    if (PdhGetFormattedCounterArray(c, 0x00000400, ref sz, ref cnt, mem) == 0) {
                        int itemSize = Marshal.SizeOf(typeof(PDH_FMT_COUNTERVALUE_ITEM));
                        for (int i = 0; i < cnt; i++) {
                            var it = (PDH_FMT_COUNTERVALUE_ITEM)Marshal.PtrToStructure(IntPtr.Add(mem, i * itemSize), typeof(PDH_FMT_COUNTERVALUE_ITEM));
                            string name = Marshal.PtrToStringUni(it.szName);
                            if (string.IsNullOrEmpty(name)) continue;
                            var m = Regex.Match(name, @"pid_(\d+)");
                            if (m.Success) {
                                int pid = int.Parse(m.Groups[1].Value);
                                double mb = it.longValue / 1048576.0;
                                double prev;
                                map.TryGetValue(pid, out prev);
                                map[pid] = prev + mb;
                            }
                        }
                    }
                } finally {
                    Marshal.FreeHGlobal(mem);
                }
            } catch {
            } finally {
                if (q != IntPtr.Zero) PdhCloseQuery(q);
            }
            return map;
        }

        static double CollectAdapterCounterMb(string counterPath, string luidTag) {
            double matchedMb = -1;
            double maxMb = 0;
            IntPtr q = IntPtr.Zero;
            IntPtr c = IntPtr.Zero;
            try {
                if (PdhOpenQuery(null, IntPtr.Zero, out q) != 0) return 0;
                if (PdhAddEnglishCounter(q, counterPath, IntPtr.Zero, out c) != 0) return 0;
                if (PdhCollectQueryData(q) != 0) return 0;
                uint sz = 0, cnt = 0;
                PdhGetFormattedCounterArray(c, 0x00000400, ref sz, ref cnt, IntPtr.Zero);
                if (sz == 0 || cnt == 0) return 0;
                IntPtr mem = Marshal.AllocHGlobal((int)sz);
                try {
                    if (PdhGetFormattedCounterArray(c, 0x00000400, ref sz, ref cnt, mem) == 0) {
                        int itemSize = Marshal.SizeOf(typeof(PDH_FMT_COUNTERVALUE_ITEM));
                        for (int i = 0; i < cnt; i++) {
                            var it = (PDH_FMT_COUNTERVALUE_ITEM)Marshal.PtrToStructure(IntPtr.Add(mem, i * itemSize), typeof(PDH_FMT_COUNTERVALUE_ITEM));
                            string name = Marshal.PtrToStringUni(it.szName) ?? "";
                            double mb = it.longValue / 1048576.0;
                            if (!string.IsNullOrEmpty(luidTag) && name.IndexOf(luidTag, StringComparison.OrdinalIgnoreCase) >= 0) {
                                matchedMb = mb;
                            }
                            if (mb > maxMb) maxMb = mb;
                        }
                    }
                } finally {
                    Marshal.FreeHGlobal(mem);
                }
            } catch {
            } finally {
                if (q != IntPtr.Zero) PdhCloseQuery(q);
            }
            return matchedMb >= 0 ? matchedMb : maxMb;
        }

        public static double GetAdapterDedicatedUsedMb() {
            long dedCap;
            string luidTag = GetPrimaryAdapterInfo(out dedCap);
            double dedUsed = CollectAdapterCounterMb("\\GPU Adapter Memory(*)\\Dedicated Usage", luidTag);
            // Integrated / APU unified memory GPUs expose tiny UMA Dedicated buffers and allocate mostly in Shared Usage.
            if (dedCap < 1024 && dedUsed < 256) {
                double shUsed = CollectAdapterCounterMb("\\GPU Adapter Memory(*)\\Shared Usage", luidTag);
                if (shUsed > dedUsed) return dedUsed + shUsed;
            }
            return dedUsed;
        }
    }
}
'@
}

# Visual effects toggled via SystemParametersInfo (Font smoothing is kept enabled for readability).
$SPI = [ordered]@{
    UIEffects              = 0x103E, 0x103F
    ClientAreaAnimation    = 0x1042, 0x1043
    MenuAnimation          = 0x1002, 0x1003
    ComboBoxAnimation      = 0x1004, 0x1005
    ListBoxSmoothScrolling = 0x1006, 0x1007
    GradientCaptions       = 0x1008, 0x1009
    MenuFade               = 0x1012, 0x1013
    SelectionFade          = 0x1014, 0x1015
    TooltipAnimation       = 0x1016, 0x1017
    TooltipFade            = 0x1018, 0x1019
    CursorShadow           = 0x101A, 0x101B
    DropShadow             = 0x1024, 0x1025
}

$adv = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced'
$winBuild = 0
try { $winBuild = [int](Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion' -Name CurrentBuildNumber -ErrorAction SilentlyContinue).CurrentBuildNumber } catch {}
$isWin11 = $winBuild -ge 22000
# User-scoped HKCU registry keys backed up before optimization and restored on demand.
# opt = value set during optimization ($null = backed up only, not modified directly here).
$REG = @(
    @{ id = 'transparency';     k = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize';     n = 'EnableTransparency';        t = 'DWord';  opt = 0 }
    @{ id = 'visualfx';         k = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects'; n = 'VisualFXSetting';           t = 'DWord';  opt = 3 }
    @{ id = 'taskbareffects';   k = $adv;                                                                     n = 'TaskbarAnimations';         t = 'DWord';  opt = 0 }
    @{ id = 'taskbareffects';   k = $adv;                                                                     n = 'ListviewAlphaSelect';       t = 'DWord';  opt = 0 }
    @{ id = 'taskbareffects';   k = $adv;                                                                     n = 'ListviewShadow';            t = 'DWord';  opt = 0 }
    @{ id = 'widgets';          k = $adv;                                                                     n = 'TaskbarDa';                 t = 'DWord';  opt = $(if ($isWin11) { 0 } else { $null }) }
    @{ id = 'searchhighlights'; k = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Search';                 n = 'IsDynamicSearchBoxEnabled'; t = 'DWord';  opt = 0 }
    @{ id = 'aeropeek';         k = 'HKCU:\Software\Microsoft\Windows\DWM';                                   n = 'EnableAeroPeek';            t = 'DWord';  opt = 0 }
    @{ id = 'thumbnails';       k = 'HKCU:\Software\Microsoft\Windows\DWM';                                   n = 'AlwaysHibernateThumbnails'; t = 'DWord';  opt = 0 }
    @{ id = 'gamedvr';          k = 'HKCU:\System\GameConfigStore';                                           n = 'GameDVR_Enabled';           t = 'DWord';  opt = 0 }
    @{ id = 'gamedvr';          k = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\GameDVR';                n = 'AppCaptureEnabled';         t = 'DWord';  opt = 0 }
    @{ id = 'gamedvr';          k = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\GameDVR';                n = 'HistoricalCaptureEnabled';  t = 'DWord';  opt = 0 }
    @{ id = 'gamemode';         k = 'HKCU:\Software\Microsoft\GameBar';                                       n = 'AutoGameModeEnabled';       t = 'DWord';  opt = 1 }
    @{ id = 'gamebarpop';       k = 'HKCU:\Software\Microsoft\GameBar';                                       n = 'ShowStartupPanel';          t = 'DWord';  opt = 0 }
    @{ id = 'gamebarpop';       k = 'HKCU:\Software\Microsoft\GameBar';                                       n = 'UseNexusForGameBarEnabled'; t = 'DWord';  opt = 0 }
    @{ id = 'ambientlight';     k = 'HKCU:\Software\Microsoft\Lighting';                                      n = 'AmbientLightingEnabled';    t = 'DWord';  opt = $(if ($isWin11) { 0 } else { $null }) }
    @{ id = 'wallpaper';        k = 'HKCU:\Control Panel\Desktop';                                            n = 'WallpaperStyle';            t = 'String'; opt = $null }
    @{ id = 'wallpaper';        k = 'HKCU:\Control Panel\Desktop';                                            n = 'TileWallpaper';             t = 'String'; opt = $null }
    @{ id = 'wallpaper';        k = 'HKCU:\Control Panel\Desktop';                                            n = 'WallPaper';                 t = 'String'; opt = $null }
    @{ id = 'visualfx';         k = 'HKCU:\Control Panel\Desktop';                                            n = 'UserPreferencesMask';       t = 'Binary'; opt = $null }
)

function Get-Prop($o, $k) {
    if ($null -eq $o) { return $null }
    if ($o -is [System.Collections.IDictionary]) {
        if ($o.Contains($k)) { return $o[$k] }
        return $null
    }
    $p = $o.PSObject.Properties[$k]
    if ($p) { return $p.Value }
    return $null
}

function Get-BootSessionId {
    try { return (Get-CimInstance Win32_OperatingSystem -ErrorAction Stop).LastBootUpTime.ToString('s') }
    catch { return 'unknown-boot' }
}

function Read-EstadoSesion {
    if (-not (Test-Path -LiteralPath $sesionFile)) { return $null }
    try { return (Get-Content -LiteralPath $sesionFile -Raw -Encoding UTF8 | ConvertFrom-Json) }
    catch { return $null }
}

function Write-EstadoSesion([bool]$optimizado, [string]$bootId, [switch]$SoloApps) {
    $prev = Read-EstadoSesion
    $fechaOpt = if ($optimizado) {
        if ($prev -and $prev.optimizadoEnSesion -and $prev.fechaAplicacion -and $SoloApps) { $prev.fechaAplicacion }
        else { (Get-Date).ToString('s') }
    } else { $null }
    $obj = [ordered]@{
        bootId             = $bootId
        optimizadoEnSesion = $optimizado
        fechaAplicacion    = $fechaOpt
        ultimaLimpiezaApps = (Get-Date).ToString('s')
    }
    $obj | ConvertTo-Json -Depth 3 | Set-Content -LiteralPath $sesionFile -Encoding UTF8
}

function Get-Efectos {
    $r = [ordered]@{}
    foreach ($k in $SPI.Keys) { $v = 0; [void][VramOpt.Win32]::SpiGet($SPI[$k][0], 0, [ref]$v, 0); $r[$k] = [int]$v }
    $v = 0; [void][VramOpt.Win32]::SpiGet(0x26, 0, [ref]$v, 0); $r['DragFullWindows'] = [int]$v
    $a = [int[]](8, 0); [void][VramOpt.Win32]::SpiArr(0x48, 8, $a, 0); $r['MinAnimate'] = $a[1]
    return $r
}

function Set-Efectos($vals) {
    $orden = @('UIEffects') + @($SPI.Keys | Where-Object { $_ -ne 'UIEffects' })
    foreach ($k in $orden) {
        $val = Get-Prop $vals $k
        if ($null -ne $val) { [void][VramOpt.Win32]::SpiPtr($SPI[$k][1], 0, [IntPtr][int]$val, 3) }
    }
    $dfw = Get-Prop $vals 'DragFullWindows'
    if ($null -ne $dfw) { [void][VramOpt.Win32]::SpiPtr(0x25, [uint32]$dfw, [IntPtr]::Zero, 3) }
    $ma = Get-Prop $vals 'MinAnimate'
    if ($null -ne $ma) { $a = [int[]](8, [int]$ma); [void][VramOpt.Win32]::SpiArr(0x49, 8, $a, 3) }
}

function Get-Reg($e) {
    try { $v = (Get-ItemProperty -Path $e.k -Name $e.n -ErrorAction Stop).($e.n) }
    catch { return [ordered]@{ k = $e.k; n = $e.n; t = $e.t; existe = $false; v = $null } }
    if ($e.t -eq 'Binary') { $v = [Convert]::ToBase64String([byte[]]$v) }
    return [ordered]@{ k = $e.k; n = $e.n; t = $e.t; existe = $true; v = $v }
}

function Set-Reg($k, $n, $t, $v) {
    if (-not (Test-Path $k)) { New-Item -Path $k -Force | Out-Null }
    if ($t -eq 'Binary') { $v = [Convert]::FromBase64String($v) }
    Set-ItemProperty -Path $k -Name $n -Value $v -Type $t
}

function Test-RegEquals($e, $targetVal) {
    $cur = Get-Reg $e
    if (-not $cur.existe) { return $false }
    if ($e.t -eq 'DWord') { return ([int]$cur.v -eq [int]$targetVal) }
    return ([string]$cur.v -eq [string]$targetVal)
}

function Test-WindowsOptimizado {
    $wp = (Get-ItemProperty 'HKCU:\Control Panel\Desktop' -Name WallPaper -ErrorAction SilentlyContinue).WallPaper
    if (-not [string]::IsNullOrEmpty([string]$wp)) { return $false }
    foreach ($e in $REG) {
        if ($null -ne $e.opt -and -not (Test-RegEquals $e $e.opt)) { return $false }
    }
    return $true
}

function Send-CambioAjustes {
    $r = [UIntPtr]::Zero
    foreach ($l in 'ImmersiveColorSet', 'WindowsThemeElement', 'Policy') {
        [void][VramOpt.Win32]::SendMessageTimeout([IntPtr]0xffff, 0x1A, [UIntPtr]::Zero, $l, 2, 1000, [ref]$r)
    }
}

function Set-Fondo([string]$ruta) {
    [void][VramOpt.Win32]::SpiStr(0x14, 0, $ruta, 3)
}

function Resolve-FondoOriginal($foto) {
    if ($foto -and $foto.fondo -and (Test-Path -LiteralPath $foto.fondo)) { return $foto.fondo }
    $local = Get-ChildItem -Path "$fondoBase.*" -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($local) { return $local.FullName }
    return ''
}

function Save-Foto {
    $fondo = ''
    $wp = (Get-ItemProperty 'HKCU:\Control Panel\Desktop' -Name WallPaper -ErrorAction SilentlyContinue).WallPaper
    if ($wp -and (Test-Path -LiteralPath $wp)) {
        try {
            $bytes = [IO.File]::ReadAllBytes($wp)
            $ext = '.jpg'
            if ($bytes.Length -ge 4) {
                if ($bytes[0] -eq 0xFF -and $bytes[1] -eq 0xD8) { $ext = '.jpg' }
                elseif ($bytes[0] -eq 0x89 -and $bytes[1] -eq 0x50) { $ext = '.png' }
                elseif ($bytes[0] -eq 0x42 -and $bytes[1] -eq 0x4D) { $ext = '.bmp' }
                elseif ($bytes[0] -eq 0x52 -and $bytes[1] -eq 0x49) { $ext = '.webp' }
            }
            Get-ChildItem -Path "$fondoBase.*" -ErrorAction SilentlyContinue | Remove-Item -Force -ErrorAction SilentlyContinue
            $fondo = $fondoBase + $ext
            Copy-Item -LiteralPath $wp -Destination $fondo -Force
        } catch {
            $fondo = Resolve-FondoOriginal $null
        }
    } else {
        $fondo = Resolve-FondoOriginal $null
    }
    $foto = [ordered]@{
        fecha    = (Get-Date).ToString('s')
        efectos  = Get-Efectos
        registro = @($REG | ForEach-Object { Get-Reg $_ })
        fondo    = $fondo
    }
    $foto | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath $fotoFile -Encoding UTF8
}

function Ensure-FotoKeys {
    if (-not (Test-Path -LiteralPath $fotoFile)) { return }
    $foto = Get-Content -LiteralPath $fotoFile -Raw -Encoding UTF8 | ConvertFrom-Json
    $regList = New-Object System.Collections.ArrayList
    foreach ($item in @($foto.registro)) { [void]$regList.Add($item) }
    $changed = $false
    foreach ($e in $REG) {
        $existsInFoto = $false
        foreach ($x in $regList) { if ($x.k -eq $e.k -and $x.n -eq $e.n) { $existsInFoto = $true; break } }
        if (-not $existsInFoto) {
            [void]$regList.Add((Get-Reg $e))
            $changed = $true
        }
    }
    $resolvedFondo = Resolve-FondoOriginal $foto
    if ($resolvedFondo -and $foto.fondo -ne $resolvedFondo) {
        $foto.fondo = $resolvedFondo
        $changed = $true
    }
    if ($changed) {
        $foto.registro = @($regList)
        $foto | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath $fotoFile -Encoding UTF8
    }
}

function Restart-Explorador {
    Get-Process explorer -ErrorAction SilentlyContinue | Stop-Process -Force
    for ($i = 0; $i -lt 20; $i++) {
        Start-Sleep -Milliseconds 250
        if (Get-Process explorer -ErrorAction SilentlyContinue) { break }
    }
    if (-not (Get-Process explorer -ErrorAction SilentlyContinue)) {
        Start-Process explorer.exe
        Start-Sleep -Seconds 2
    }
}

function Invoke-SingleTweak([string]$tweakId, [bool]$revert) {
    $foto = if (Test-Path -LiteralPath $fotoFile) { Get-Content -LiteralPath $fotoFile -Raw -Encoding UTF8 | ConvertFrom-Json } else { $null }
    $restartExp = $false

    if ($tweakId -eq 'dwmflush') {
        if (-not $revert) {
            Restart-Explorador
            Write-Host (T "Explorador reiniciado: memoria DWM liberada." "Explorer restarted: DWM surface memory flushed.") -ForegroundColor Green
        }
        return
    }

    if ($tweakId -eq 'wallpaper') {
        if ($revert) {
            $fondoOk = Resolve-FondoOriginal $foto
            if ($fondoOk) { Set-Fondo $fondoOk } else { Set-Fondo '' }
        } else {
            Set-Fondo ''
        }
        Send-CambioAjustes
        return
    }

    if ($tweakId -eq 'draganim') {
        if ($revert -and $foto -and $foto.efectos) {
            $dfw = Get-Prop $foto.efectos 'DragFullWindows'
            $ma = Get-Prop $foto.efectos 'MinAnimate'
            if ($null -ne $dfw) { [void][VramOpt.Win32]::SpiPtr(0x25, [uint32]$dfw, [IntPtr]::Zero, 3) }
            if ($null -ne $ma) { $a = [int[]](8, [int]$ma); [void][VramOpt.Win32]::SpiArr(0x49, 8, $a, 3) }
        } else {
            $val = if ($revert) { 1 } else { 0 }
            [void][VramOpt.Win32]::SpiPtr(0x25, [uint32]$val, [IntPtr]::Zero, 3)
            $a = [int[]](8, $val); [void][VramOpt.Win32]::SpiArr(0x49, 8, $a, 3)
        }
        Send-CambioAjustes
        return
    }

    if ($tweakId -eq 'igpuoffload') {
        $dxKey = 'HKCU:\Software\Microsoft\DirectX\UserGpuPreferences'
        $candidates = @(
            (Join-Path $env:ProgramFiles 'Google\Chrome\Application\chrome.exe'),
            (Join-Path ${env:ProgramFiles(x86)} 'Microsoft\Edge\Application\msedge.exe'),
            (Join-Path $env:ProgramFiles 'BraveSoftware\Brave-Browser\Application\brave.exe'),
            (Join-Path $env:LocalAppData 'BraveSoftware\Brave-Browser\Application\brave.exe'),
            (Join-Path $env:LocalAppData 'Discord\Update.exe'),
            (Join-Path $env:AppData 'Spotify\Spotify.exe')
        ) | Where-Object { $_ -and (Test-Path -LiteralPath $_) }
        if ($revert) {
            if (Test-Path $dxKey) {
                foreach ($exe in $candidates) {
                    if (Get-ItemProperty -Path $dxKey -Name $exe -ErrorAction SilentlyContinue) {
                        Remove-ItemProperty -Path $dxKey -Name $exe -ErrorAction SilentlyContinue
                    }
                }
            }
        } else {
            if (-not (Test-Path $dxKey)) { New-Item -Path $dxKey -Force | Out-Null }
            foreach ($exe in $candidates) {
                Set-ItemProperty -Path $dxKey -Name $exe -Value 'GpuPreference=1;' -Type String
            }
        }
        return
    }

    if ($tweakId -eq 'visualfx' -and -not $revert) {
        $off = [ordered]@{}; foreach ($k in $SPI.Keys) { $off[$k] = 0 }
        Set-Efectos $off
    } elseif ($tweakId -eq 'visualfx' -and $revert -and $foto -and $foto.efectos) {
        Set-Efectos $foto.efectos
    }

    $targets = @($REG | Where-Object { $_.id -eq $tweakId })
    foreach ($e in $targets) {
        if ($revert) {
            $bak = $null
            if ($foto -and $foto.registro) {
                foreach ($r in @($foto.registro)) { if ($r.k -eq $e.k -and $r.n -eq $e.n) { $bak = $r; break } }
            }
            if ($bak) {
                if ($bak.existe) { Set-Reg $bak.k $bak.n $bak.t $bak.v }
                elseif (Get-ItemProperty -Path $e.k -Name $e.n -ErrorAction SilentlyContinue) { Remove-ItemProperty -Path $e.k -Name $e.n }
            } elseif ($null -ne $e.opt) {
                $defVal = if ($e.n -eq 'AutoGameModeEnabled') { 1 } elseif ($e.n -eq 'VisualFXSetting') { 0 } else { 1 }
                Set-Reg $e.k $e.n $e.t $defVal
            }
        } elseif ($null -ne $e.opt) {
            Set-Reg $e.k $e.n $e.t $e.opt
        }
        if ($e.n -in 'EnableTransparency', 'VisualFXSetting', 'TaskbarAnimations', 'EnableAeroPeek', 'TaskbarDa', 'IsDynamicSearchBoxEnabled') {
            $restartExp = $true
        }
    }

    Send-CambioAjustes
    if ($restartExp) { Restart-Explorador }
}

function Get-VramPorProceso {
    $r = @{}
    $dict = [VramOpt.Pdh]::GetVramByPid()
    foreach ($kv in $dict.GetEnumerator()) { $r[$kv.Key] = [double]$kv.Value }
    return $r
}

function Get-VramTotalAdaptador {
    return [math]::Round([VramOpt.Pdh]::GetAdapterDedicatedUsedMb())
}

function Get-ProcessTreeMetadata {
    $parents = @{}
    $wvOwners = @{}
    try {
        $all = Get-CimInstance Win32_Process -Property ProcessId, ParentProcessId, Name, CommandLine -ErrorAction SilentlyContinue
        $wvCmds = @{}
        foreach ($proc in $all) {
            $pidInt = [int]$proc.ProcessId
            $parents[$pidInt] = [int]$proc.ParentProcessId
            if ($proc.Name -eq 'msedgewebview2.exe') {
                $wvCmds[$pidInt] = [string]$proc.CommandLine
            }
        }
        foreach ($kv in $wvCmds.GetEnumerator()) {
            if ($kv.Value -match '--webview-exe-name=([^\s"]+?)(?:\.exe)?(?:\s|"|$)') {
                $wvOwners[$kv.Key] = $Matches[1]
            } elseif ($parents.ContainsKey($kv.Key) -and $wvCmds.ContainsKey($parents[$kv.Key])) {
                $pCmd = $wvCmds[$parents[$kv.Key]]
                if ($pCmd -match '--webview-exe-name=([^\s"]+?)(?:\.exe)?(?:\s|"|$)') {
                    $wvOwners[$kv.Key] = $Matches[1]
                }
            }
        }
    } catch {}
    return @{ Parents = $parents; WebViewOwners = $wvOwners }
}

$winSystemNames = @(
    'dwm', 'explorer', 'csrss', 'System', 'Idle', 'Registry', 'smss', 'wininit', 'winlogon', 'services', 'lsass',
    'svchost', 'sihost', 'ShellHost', 'StartMenuExperienceHost', 'ShellExperienceHost', 'ctfmon', 'fontdrvhost',
    'LogonUI', 'LockApp', 'audiodg', 'dllhost', 'RuntimeBroker', 'taskhostw', 'ApplicationFrameHost',
    'TextInputHost', 'TabTip', 'SearchHost', 'SearchIndexer', 'WmiPrvSE', 'dasHost', 'spoolsv',
    'nvcontainer', 'NVDisplay.Container', 'RadeonSoftware', 'AMDRSServ', 'cncmd', 'igfxCUIService', 'igfxEM',
    'MsMpEng', 'NisSrv', 'SecurityHealthService', 'SecurityHealthSystray'
)

function Show-Vram($titulo) {
    $v = Get-VramPorProceso
    $meta = Get-ProcessTreeMetadata
    $owners = $meta.WebViewOwners
    $totProcs = [math]::Round(($v.Values | Measure-Object -Sum).Sum)
    $totGpu = Get-VramTotalAdaptador

    $winProcMb = 0.0
    $rows = @()
    foreach ($kv in $v.GetEnumerator()) {
        $proc = Get-Process -Id $kv.Key -ErrorAction SilentlyContinue
        $name = if ($proc) { $proc.ProcessName } else { "pid_$($kv.Key)" }
        if ($name -eq 'msedgewebview2' -and $owners.ContainsKey([int]$kv.Key)) {
            $name = $owners[[int]$kv.Key]
            $dispName = "$name (WebView2)"
        } else {
            $dispName = $name
        }
        if ($winSystemNames -contains $name) {
            $winProcMb += [double]$kv.Value
        }
        if ($kv.Value -ge 1) {
            $rows += [pscustomobject]@{ Proceso = $dispName; MB = [double]$kv.Value }
        }
    }

    $driverOverhead = if ($totGpu -gt $totProcs) { $totGpu - $totProcs } else { 0 }
    $winTotal = [math]::Round($winProcMb + $driverOverhead)

    if ($totGpu -gt 0) {
        Write-Host ((T "{0}: {1} MB VRAM GPU total | Windows: {2} MB | Programas: {3} MB" "{0}: {1} MB total GPU VRAM | Windows: {2} MB | Apps: {3} MB") -f $titulo, $totGpu, $winTotal, $totProcs) -ForegroundColor Green
    } else {
        Write-Host ((T "{0}: {1} MB VRAM en procesos | Windows: {2} MB" "{0}: {1} MB VRAM in processes | Windows: {2} MB") -f $titulo, $totProcs, [math]::Round($winProcMb)) -ForegroundColor Green
    }
    $ramUsed = [math]::Round([VramOpt.Win32]::GetRamUsedMb())
    $ramTot  = [math]::Round([VramOpt.Win32]::GetRamTotalMb())
    if ($ramTot -gt 0) {
        Write-Host ((T "   RAM del PC: {0} / {1} MB en uso" "   System RAM: {0} / {1} MB used") -f $ramUsed, $ramTot) -ForegroundColor Cyan
    }
    $rows | Group-Object Proceso |
        ForEach-Object { [pscustomobject]@{ Proceso = $_.Name; MB = [math]::Round(($_.Group | Measure-Object MB -Sum).Sum) } } |
        Sort-Object MB -Descending | Select-Object -First 8 |
        ForEach-Object { Write-Host ("   {0,5} MB  {1}" -f $_.MB, $_.Proceso) }
    if ($totGpu -gt 0) { return $totGpu }
    return $totProcs
}

function Invoke-SafeRamTrim([hashtable]$skipPids) {
    $trimmed = 0
    $sesion = (Get-Process -Id $PID).SessionId
    $fgPid = [VramOpt.Win32]::GetForegroundPid()
    foreach ($p in (Get-Process -ErrorAction SilentlyContinue)) {
        try {
            if ($p.SessionId -ne $sesion) { continue }
            if ($p.Id -eq $PID -or $p.Id -eq $fgPid) { continue }
            if ($skipPids -and $skipPids.ContainsKey([int]$p.Id)) { continue }
            if ([VramOpt.Win32]::TrimProcessWorkingSet([int]$p.Id)) { $trimmed++ }
        } catch {}
    }
    return $trimmed
}
