# VRAM & RAM Optimizer by cloyenn (v1.1)

Free, **100% Open Source (`GNU GPL v3.0`)** Windows 10/11 utility to **reclaim GPU VRAM, System RAM, and DXGI Video Memory budget for demanding PC games** — calibrated dynamically for **all GPU capacities and memory types** (`2 GB–24+ GB` dedicated GDDR/HBM and integrated `iGPU/APU`).

> **100% Transparent & Auditable:** Zero internet access, zero telemetry, zero hidden background services (~15 MB RAM while open; Windows registry/system tweaks run with **0% CPU / 0 MB RAM** in the background). Full readable C# and PowerShell source code is included under `fuente/` and root scripts.

---

## What's New in v1.1 / Novedades en v1.1

- **Dynamic Windows VRAM Reserve Tune (`System → VRAM Reserve` & `vram-reserva.cmd`):**
  - Automatically detects your GPU capacity (`2 GB`, `4 GB`, `6 GB`, `8 GB`, `12+ GB`, or `iGPU/APU`) and reads your **live DXGI budget** (`IDXGIAdapter3::QueryVideoMemoryInfo`).
  - Safely trims Windows' fixed WDDM reservation (`dxgmms2.sys`: `VideoMemoryFragmentationBuffer` & `ProcessBudgetCapBuffer`) in 3 calibrated presets (`Conservative`, `Balanced`, `Aggressive`) with live **MB and `%` gain calculations**, plus **1-click restore to Windows defaults**.
  - **Honest Scale Notice:** Because Windows caps its default reserve at **`768 MB` max** (`512 + 256 MB`), freeing `~300–530 MB` makes a **major difference (`+6% to +14%`) on `2–6 GB` GPUs** (e.g. RTX 2060 6 GB jumping from `5,187 MB` to `5,597–5,716 MB` DXGI budget), moderate help on `8 GB` (`+4%–7%`), and minimal visible impact on `12–16+ GB` GPUs (`+2%–3%`).
- **Clearer Available RAM Display (`Optimizer`):**
  - Replaces confusing `"Reclaimable cache"` warnings with an unambiguous green meter: **`Available: X.X GB (free + standby)`** (`Blue: in use · Green: ready for games`), making it obvious that Windows standby memory is immediately reusable.
- **Expanded System Hub (`System`):**
  - **Performance:** Smart Auto-RAM cleaner with clear **`If RAM > 75% / 80% / 85%`** threshold toggle, **EcoQoS Efficiency Mode** for background browsers/Discord, **`0.5 ms` low-latency timer**, **Standby Guard** (`< 1.0 GB free`), Power Plan switcher, and SSD Hibernation toggle (`hiberfil.sys`).
  - **Cleaner & GPU:** Quick cleanup for Windows/User Temp, Recycle Bin, Thumbnails, and **DirectX / NVIDIA / AMD Shader Caches**.
  - **Network & Startup / Privacy & Apps:** Startup item toggle, 1-click DNS switcher + TCP low-latency tweaks, Windows telemetry/privacy controls, and optional UWP bloatware removal.
- **Globe Language Switcher (`ES / EN / Auto`):**
  - Auto-detects Windows display language on first launch (`Español` / `English`), with a **Globe button** in the top bar to switch anytime and save your choice locally.

---

## Quick Start / Uso rápido

1. Download **`VRAM-Optimizer-v1.1.0-win64.zip`** from **GitHub Releases** and extract it to a folder.
2. *(Optional)* Verify SHA-256 checksums against `SHA256SUMS.txt` or compile directly from source (see [SECURITY.md](SECURITY.md)).
3. Run **`VRAM Optimizer.exe`** *(if Windows SmartScreen prompts because the binary is not EV code-signed, click **More info → Run anyway**, or compile it yourself locally via `fuente\compilar.ps1`)*.
4. In **Optimizer**: click **Clean RAM only (keep apps)** or check background apps (`Auto-select` never closes your foreground app, protected OS processes, or running games; browsers & heavy apps always ask confirmation) and click **Optimize**.
5. In **System → VRAM Reserve**: inspect your GPU's live DXGI budget, test **Conservative** or **Balanced**, and **reboot Windows** to apply (`0% CPU / 0 MB RAM` overhead while gaming).
6. After gaming, click **Restore Windows** in **Optimizer** to revert visual `HKCU` effects and your desktop wallpaper in 1 click.

### Standalone CLI Tools (Optional)
```powershell
.\optimizar.ps1 -Simular               # Dry-run preview without changing or closing anything
.\optimizar.ps1 -SoloRam               # Safe RAM working-set trim only, closing no apps
.\optimizar.ps1 -SoloAjustes           # Apply HKCU visual tweaks + safe RAM trim only
.\restaurar.ps1                        # Restore backed-up Windows HKCU settings & wallpaper
.\vram-reserva.cmd                     # Interactive per-GPU DXGI VRAM reserve & audit CLI
```

---

## Build from Source / Compilar desde código fuente

No Visual Studio or external downloads needed — build cleanly with Windows' built-in .NET 4 compiler:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\fuente\compilar.ps1
```

Or invoke `csc.exe` directly:
```powershell
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 /win32icon:.\fuente\icono.ico /out:".\VRAM Optimizer.exe" /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Management.dll /r:System.Core.dll .\fuente\VramOptimizer.cs
```

See [SECURITY.md](SECURITY.md) for the exact list of registry keys (`HKCU` and on-demand `HKLM`), protection rules, and SHA-256 verification steps.

---

## License / Licencia

**Copyright (C) 2026 cloyenn — Licensed under GNU GPL v3.0 (`GPL-3.0-or-later`).**  
Open source: anyone may inspect, fork, modify, build, and redistribute this software under the terms of **GPL-3.0**, provided derivative works remain open source under GPL-3.0 with original author credit (`cloyenn`) preserved. See [LICENSE.txt](LICENSE.txt).
