# VRAM & RAM Optimizer by cloyenn

Free, transparent Windows 10/11 utility (**v1.0**) to **reclaim GPU VRAM and System RAM for any demanding PC game** (designed for **all GPU memory capacities and types** — `2 GB–24+ GB` dedicated GDDR/HBM as well as integrated `iGPU/APU` unified shared memory).  
Automatically adapts to your Windows display language (**English** / **Español**).

> **Legal Notice:** Free for personal use with **readable source code for public security auditing**. All rights reserved (**copying, modifying, rebranding, forking for redistribution, or commercial use is strictly prohibited**). See [LICENSE.txt](LICENSE.txt).

---

## Key Features / Características principales

- **VRAM + RAM Optimizer (Native Windows APIs):**
  - **Safe RAM Trim (No Admin, No Apps Closed):** Trims dormant Working Set RAM from background apps (`SetProcessWorkingSetSizeEx`) while protecting Windows, anti-cheats, your foreground app, and running games.
  - **Optional Deep Windows Cache Clean (Admin UAC):** When enabled, invokes native Windows NT memory APIs (`NtSetSystemInformation`: low-priority standby purge, system file cache flush, and Win10/11 page combining) implemented in original C#.
- **Live VRAM & RAM Telemetry:** Separates Windows vs Apps VRAM (in `MB`) and Free VRAM (in `GB` + `MB`), plus System RAM usage vs reclaimable cache.
- **Heavy-App & Browser Confirmation:** `Auto-select` targets real VRAM consumers (including browsers), while browsers and heavy apps (`>= 250 MB` RAM or `>= 150 MB` VRAM) always show an explicit confirmation modal (`Cancel` / `Skip these` / `Yes, close them`) before closing.
- **All GPU Vendors & Memory Types (NVIDIA, AMD, Intel + dGPU / iGPU / APU):** Uses DXGI (`IDXGIAdapter1`) and PDH counters.
- **Full Windows (`HKCU`) & In-Game Settings View:** Displays all detected `HKCU` Windows tweaks (user-only, 100% reversible) plus GPU-calibrated In-Game recommendations.
- **1-Click Restore (`Restaurar Windows`):** Backs up original settings (`ajustes-originales.json`) and wallpaper (`fondo-original.*`) before making changes.

---

## Quick Start / Uso rápido
1. Download the ZIP from **GitHub Releases** and extract it to a folder.
2. *(Optional)* Verify checksums in `SHA256SUMS.txt` or build yourself directly from readable source (see [SECURITY.md](SECURITY.md)).
3. Run **`VRAM Optimizer.exe`** *(if Windows SmartScreen prompts because the binary is not EV code-signed, click **More info -> Run anyway** or compile locally via `compilar.ps1`)*.
4. Click **Clean RAM only (keep apps)** to free dormant RAM without closing anything, or select background apps and click **Optimize**.
5. Open **Tweaks** (`Ajustes`) to inspect all detected Windows settings (`HKCU`) and In-Game recommendations.
6. After gaming, click **Restore Windows** (`Restaurar Windows`) to return animations, transparency, and your wallpaper.

### CLI Usage (Optional)
```powershell
.\optimizar.ps1 -Simular               # Dry-run preview without changing or closing anything
.\optimizar.ps1 -SoloRam               # Safe RAM working-set trim only, closing no apps
.\optimizar.ps1 -ForzarWindows         # Force reapplying Windows tweaks ignoring session cache
.\optimizar.ps1 -SoloAjustes           # Apply Windows tweaks + safe RAM trim only, closing no apps
.\optimizar.ps1 -AplicarTweak gamedvr  # Apply a single internal Windows tweak
.\optimizar.ps1 -RevertirTweak gamedvr # Revert a single internal Windows tweak
.\restaurar.ps1                        # Restore original backed-up Windows settings
```

---

## Build from Source / Compilar desde código fuente
No Visual Studio or external downloads needed — build cleanly with Windows' built-in .NET 4 compiler:
```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\fuente\compilar.ps1
```
See [SECURITY.md](SECURITY.md) for the exact list of `HKCU` registry keys and SHA-256 verification steps.

---

## License / Licencia
**Copyright (c) 2026 cloyenn. All Rights Reserved.**  
Free personal use and read-only source inspection permitted. Copying, modifying, rebranding, public forking for redistribution, or commercial distribution is strictly prohibited. See [LICENSE.txt](LICENSE.txt).
