# Security, Transparency & Verification — VRAM & RAM Optimizer by cloyenn

This software is published **source-available (read-only)** specifically so every user and security reviewer can verify that it is 100% clean before running it.

## 1. Zero Privileged / Invasive Behavior (Optional UAC Only for Deep RAM Standby Cache)
- **No Administrator (UAC) rights required for normal use:** VRAM/RAM monitoring, closing selected apps, safe RAM working-set trimming, and all Windows visual tweaks run strictly inside your standard user session (`HKCU` = `HKEY_CURRENT_USER`, your personal user settings only). It never touches `HKLM`, never disables Windows Update/Defender, and never deletes Windows system services.
- **Optional Deep RAM Cache Clean:** If you toggle *"Deep RAM cache clean"* ON, Windows requests Administrator permission once (UAC) to invoke native Windows NT memory APIs (`NtSetSystemInformation`: low-priority standby purge, `SystemFileCacheInformationEx`, and `SystemCombinePhysicalMemoryInformation`), implemented from scratch in original C#.
- **No internet / telemetry / hidden binaries:** Neither [VramOptimizer.cs](fuente/VramOptimizer.cs) nor the PowerShell scripts (`comun.ps1`, `optimizar.ps1`, `restaurar.ps1`) contain any network APIs, downloaders, telemetry, or obfuscated payloads.
- **Protected system, active app & game guard:** Core Windows processes (`dwm`, `explorer`, `csrss`, `svchost`, security, GPU driver containers), anti-cheat services, your foreground app during RAM trim, and any active demanding game (`>= 500 MB` VRAM) are automatically protected. Heavy apps (`>= 250 MB` RAM or `>= 150 MB` VRAM) are never auto-selected or closed without an explicit confirmation dialog.
- **Read-only system diagnostics (`VRAM Tweaks`):** Inspecting `HwSchMode`, `OverlayTestMode`, WMI video properties, or Windows build number is strictly read-only and never modifies `HKLM` or third-party app configs.
- **Registry keys backed up (`Ajustes` HKCU only):** Includes transparency, `VisualFXSetting`, taskbar/listview effects, DWM Aero Peek/thumbnails, `GameDVR` / `GameBar`, `TaskbarDa` (Win11 Widgets), `IsDynamicSearchBoxEnabled` (Search Highlights), `AmbientLightingEnabled` (Win11), and optional `DirectX\UserGpuPreferences` (when dual iGPU + dGPU exist).

## 2. Exact Windows Changes & Reversibility
Before making any change, the optimizer saves a snapshot in `ajustes-originales.json` (plus a copy of your wallpaper in `fondo-original.*`):
- Visual performance flags via Win32 `SystemParametersInfoW` (`UIEffects`, animations, fades, window shadows, Aero drag contents, minimize animation; font smoothing is left ON).
- User-level registry entries (`HKCU` only):
  - `HKCU:\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize\EnableTransparency = 0`
  - `HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects\VisualFXSetting = 3`
  - `HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\{TaskbarAnimations, ListviewAlphaSelect, ListviewShadow} = 0`
  - `HKCU:\Software\Microsoft\Windows\DWM\{EnableAeroPeek, AlwaysHibernateThumbnails} = 0`
  - `HKCU:\System\GameConfigStore\GameDVR_Enabled = 0`
  - `HKCU:\Software\Microsoft\Windows\CurrentVersion\GameDVR\{AppCaptureEnabled, HistoricalCaptureEnabled} = 0`
  - `HKCU:\Software\Microsoft\GameBar\AutoGameModeEnabled = 1`, `{ShowStartupPanel, UseNexusForGameBarEnabled} = 0`
  - `HKCU:\Software\Microsoft\Lighting\AmbientLightingEnabled = 0`
- Desktop wallpaper temporarily cleared (`Set-Fondo ''`) to free uncompressed desktop DWM VRAM.
- **One-click Restore:** `Restaurar ajustes Windows` (or `restaurar.ps1`) restores every backed-up key, visual effect, and wallpaper cleanly.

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
Inspect `fuente\VramOptimizer.cs`, `comun.ps1`, `optimizar.ps1`, and `restaurar.ps1` directly before compiling.
