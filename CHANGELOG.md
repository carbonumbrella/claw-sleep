# Changelog

## 0.9.0 (2026-12-07): Public Beta Release Preparation
- Set package version to `0.9.0` (`ClawSleep-Setup-0.9.0.0.exe`).
- Added bilingual `README.md` and `README_RU.md` documenting sleep profiles, `USB4` dock wake note, and `S4` hibernation behavior for running games.

## 1.0.0 (2026-12-06): Initial Design and Implementation
- Chose `.NET Framework 4.8` WPF (`net48`) so `ClawSleep.exe` runs out-of-the-box on Windows 11 (25H2/26H2) with zero runtime installations.
- Modeled UI and theme tokens on the shared Claw utility style (`ArcSyncSwitch` / `SaySo` `Theme.xaml`, `Theme.cs`, `HelpTip.cs`, `Lang.cs`).
- Added `SleepEngine` managing `powercfg` settings (`STANDBYIDLE`, `HIBERNATEIDLE`, `PBUTTONACTION`, `CONNECTIVITYINSTANDBY`, `RTCWAKE`, `HYBRIDSLEEP`), `wake_armed` devices, active `WakeToRun` scheduled tasks, `Kernel-Power 507` sleep telemetry, and `.ps1` script export.
- Added `LogonTask` (`--check`) to silently restore drifted power settings on logon and surface a prompt if new wake devices or `WakeToRun` tasks appear.
- Added `Wake Log` card at the bottom of the UI showing the latest `Kernel-Power 507` sleep session (`HwDrips %`, `DripsTransitions` SoC wakeups, `ActiveResidency`) and 24-hour non-user wakeups (timer owner/context and device name from `Power-Troubleshooter` Event ID `1` and `Kernel-Power 507` timer reasons, omitting normal power-button resumes), plus `ScrollViewer` sizing for compact handheld screens.
- Switched to `840x560` DIP two-column landscape layout, fixed `ReadAcDc` GUID parsing, fixed `net48` PerMonitorV2 hit-testing (`App.config`), and fixed `powercfg` UTF-8 decoding.
- Relocated project and tuning logs to `C:\ClaudeCode\WinMCPHuawei\BootCD\claw-sleep` and added Inno Setup 6 installer (`installer\ClawSleep.iss`) with uninstaller, logon task option, and default desktop shortcut.



