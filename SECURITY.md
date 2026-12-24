# Security, Transparency & Verification — VRAM & RAM Optimizer by cloyenn (v1.1)

This software is **100% open source (GNU GPL v3.0)** so every user and security reviewer can inspect, audit, and compile it from source before running it.

## 1. Transparent Operation & Least-Privilege Design
- **No Administrator (UAC) rights required for normal use:** Live VRAM/RAM monitoring (DXGI + PDH), closing selected apps, safe RAM working-set trimming, Startup `HKCU` toggles, User Temp / GPU shader cache cleanup, EcoQoS CPU priority, `0.5 ms` timer resolution, and visual `HKCU` tweaks run strictly inside your standard user session.
- **Explicit on-demand UAC elevation only when you click admin actions:**
  - Deep Standby RAM purge (`Limpieza profunda de RAM` / `Deep RAM cache clean`)
  - Windows VRAM Reserve (`Sistema → Reserva VRAM` / `vram-reserva.cmd`)
  - Power Plan / Hibernation (`powercfg`), DNS/TCP (`netsh` / `HKLM`), System Telemetry (`HKLM`), or `C:\Windows\Temp` cleanup
- **Zero internet / zero telemetry / zero hidden binaries:** Neither [VramOptimizer.cs](fuente/VramOptimizer.cs) nor the PowerShell scripts (`comun.ps1`, `optimizar.ps1`, `restaurar.ps1`, `vram-reserva.ps1`) contain any external network requests, uploaders, telemetry, or obfuscated payloads.
- **Protected system, active app & game guard:** Core Windows processes (`dwm`, `explorer`, `csrss`, `svchost`, security, GPU driver containers), anti-cheat services, your foreground app during RAM trim, and any active demanding game (`>= 500 MB` VRAM) are automatically protected. Heavy apps (`>= 250 MB` RAM or `>= 150 MB` VRAM) always require explicit confirmation before closing.

## 2. Exact Windows Changes & 1-Click Reversibility

### A. User Visual & Gaming Tweaks (`HKCU` only — `Ajustes`)
Before making any change, the optimizer saves a snapshot in `ajustes-originales.json` (plus a copy of your wallpaper in `fondo-original.*`):
- Visual performance flags via Win32 `SystemParametersInfoW` (`UIEffects`, animations, fades, window shadows, Aero drag contents, minimize animation; font smoothing stays ON).
- User-level registry entries (`HKCU` only):
  - `HKCU:\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize\EnableTransparency = 0`
  - `HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects\VisualFXSetting = 3`
  - `HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\{TaskbarAnimations, ListviewAlphaSelect, ListviewShadow} = 0`
  - `HKCU:\Software\Microsoft\Windows\DWM\{EnableAeroPeek, AlwaysHibernateThumbnails} = 0`
  - `HKCU:\System\GameConfigStore\GameDVR_Enabled = 0`
  - `HKCU:\Software\Microsoft\Windows\CurrentVersion\GameDVR\{AppCaptureEnabled, HistoricalCaptureEnabled} = 0`
  - `HKCU:\Software\Microsoft\GameBar\AutoGameModeEnabled = 1`, `{ShowStartupPanel, UseNexusForGameBarEnabled} = 0`
  - `HKCU:\Software\Microsoft\Lighting\AmbientLightingEnabled = 0`
- **One-click Restore:** `Restaurar Windows` (or `restaurar.ps1`) restores every backed-up key, visual effect, and wallpaper cleanly.

### B. Windows DXGI VRAM Reserve (`Sistema → Reserva VRAM` — on-demand Admin `HKLM`)
Only modified if you explicitly apply a preset (`Conservative`, `Balanced`, `Aggressive`):
- Registry key: `HKLM\SYSTEM\CurrentControlSet\Control\GraphicsDrivers\MemoryManager`
  - `VideoMemoryFragmentationBuffer` (`DWORD`, range `0–10`, Windows default `10`)
  - `ProcessBudgetCapBuffer` (`DWORD`, range `0–5`, Windows default `5`)
- **One-click Restore:** Clicking **Restore Windows defaults (`10% / 5%`)** deletes both values (and removes `MemoryManager` if empty). Takes effect after rebooting Windows.

## 3. How to Verify the Prebuilt Binary (`VRAM Optimizer.exe`)

### Option A — Check SHA-256 Digest
Compare the file hash against `SHA256SUMS.txt` from the matching GitHub Release:
```powershell
Get-FileHash -Algorithm SHA256 '.\VRAM Optimizer.exe'
```

### Option B — Build Yourself from Readable Source (Recommended for Zero-Trust Verification)
You do **not** need Visual Studio or third-party SDKs. Windows 10 and 11 already include the Microsoft .NET Framework 4 compiler (`csc.exe`):
```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\fuente\compilar.ps1
```
Inspect `fuente\VramOptimizer.cs`, `comun.ps1`, `optimizar.ps1`, `restaurar.ps1`, and `vram-reserva.ps1` directly before compiling.
