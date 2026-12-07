# ClawSleep

[Русская версия](README_RU.md)

Compact sleep profile, hibernation timer, and wake-source guard utility for Windows 11 handhelds (tested on MSI Claw 8 AI+ A2VM). Manages Windows `powercfg` settings without altering firmware or installing background services, packaged in a landscape `840x560` DIP interface.

![ClawSleep UI](docs/preview-dark-en.png)

## Features

- **Sleep Profiles**:
  - **Portable**: disables automatic sleep and hibernation on AC power, sets battery auto-sleep to `10 min` and hibernation after sleep to `3 h`, maps the power button to `Sleep`, disables network in standby (`CONNECTIVITYINSTANDBY = 0`), disables wake timers (`RTCWAKE = 0`), and disables hybrid sleep (`HYBRIDSLEEP = 0`).
  - **Hibernate**: maps the power button and `10 min` battery idle directly to `S4` hibernation without Modern Standby.
  - **Always Sleep**: sets `10 min` auto-sleep and `30 min` hibernation after sleep on both AC and battery.
  - **Custom**: selected automatically when individual timers or flags differ from the presets.
- **Separate Battery / AC Timers**: quick touch buttons for auto-sleep (`Off / 5m / 10m / 30m`) and hibernation after sleep (`Off / 10m / 30m / 1h / 2h / 3h`).
- **Wake Source Audit & Guard**: detects wake-armed hardware (`powercfg /devicequery wake_armed`) and active `WakeToRun` scheduled tasks, lets you hide intentional devices or disable selected ones with a single on-demand UAC prompt.
- **Wake Log**: displays the latest `Kernel-Power 507` sleep session (`HwDrips %`, SoC `DRIPS` transitions, active CPU time) and lists any non-user timer or device wakeups over the last 24 hours from `Power-Troubleshooter 1` (ignoring normal power-button resumes).
- **Logon Check (`--check`)**: optional per-user Task Scheduler logon task (no admin rights required) that silently restores drifted `powercfg` settings and opens the window only if unignored wake sources appear.
- **Script Export (`.ps1`)**: exports your current configuration into a standalone PowerShell script for backup or sharing.

## Notes on Games, Hibernation, and USB4

- **Games and S4 Hibernation**: in testing on MSI Claw 8 AI+, Modern Standby alone (`DisconnectedStandby`, `HwDrips` ~`99.6%` overnight) kept suspended games alive, whereas automatic transition to `S4` hibernation caused a running game to exit when the graphics/display stack reset. If you pause a game in sleep, set `Hibernate after sleep` to `Off` (or use a longer timeout like `3 h`).
- **USB4 / Dock Wakeups**: if you use a USB-C / Thunderbolt dock and want a mouse or keyboard to wake the console, uncheck `USB4 Root Router` before clicking `Disable (UAC)` (or click `Ignore` to hide it from logon alerts).

## Installation

Download `ClawSleep-Setup-0.9.0.0.exe` from [Releases](https://github.com/carbonumbrella/claw-sleep/releases) and run the installer.

- Targets built-in `.NET Framework 4.8` on Windows 10/11 (no extra runtime downloads required).
- Installs per-user into `%LOCALAPPDATA%\Programs\ClawSleep` without administrator rights, creates Start Menu and Desktop shortcuts, and registers a full Windows uninstaller (`unins000.exe`).
- Note: the `0.9.0` beta executable is unsigned, so Windows SmartScreen may show a prompt on first launch (`More info`, `Run anyway`).

## CLI Options

- `--apply`: silently applies `%APPDATA%\ClawSleep\config.json` and exits.
- `--check`: restores drifted `powercfg` settings silently and opens the UI only if unignored wake sources exist.
- `--set-autostart on|off`: registers or removes the logon task.
- `--quit`: closes a running UI instance cleanly.
- `--render <path.png> [--light|--dark] [--ru|--en]`: renders an off-screen UI preview.

## Build from Source

Requires `.NET SDK` (targeting `net48` with .NET Framework 4.8 targeting pack) and optionally `Inno Setup 6`:

```cmd
build.cmd
```

## License

MIT. See [LICENSE](LICENSE).
