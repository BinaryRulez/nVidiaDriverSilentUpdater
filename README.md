# nVidiaDriverSilentUpdater

[![Build](https://github.com/BinaryRulez/nVidiaDriverSilentUpdater/actions/workflows/build.yml/badge.svg)](https://github.com/BinaryRulez/nVidiaDriverSilentUpdater/actions/workflows/build.yml)
[![Latest release](https://img.shields.io/github/v/release/BinaryRulez/nVidiaDriverSilentUpdater)](https://github.com/BinaryRulez/nVidiaDriverSilentUpdater/releases/latest)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)

A small **Windows tray** utility that looks for a new NVIDIA graphics driver every day and installs it
silently when you say so. While it works, a warning stays on screen so that nobody starts a game.

![The warning shown during an update](docs/warning.png)

## Install or update

In PowerShell:

```powershell
irm https://github.com/BinaryRulez/nVidiaDriverSilentUpdater/releases/latest/download/install.ps1 | iex
```

Or download **nVidiaDriverSilentUpdater.exe** from the
[latest release](https://github.com/BinaryRulez/nVidiaDriverSilentUpdater/releases/latest) and double-click it.
It installs for the current user, without administrator rights, and starts with Windows.

The exe is not code-signed, so SmartScreen may warn you: *More info* › *Run anyway*.

Windows 10 or 11, 64-bit, with an NVIDIA GeForce card.

## Use

The app lives in the notification area as the **NVIDIA eye**. An orange dot means that a new driver is
available, a no-entry sign that an update is running.

- **Notification** "driver available": click it to start the update.
- **Left click** on the icon: card, installed driver, latest driver, log of the last update.
- **Right click**: install the driver or check now, release notes, language (English or French), updates of
  the app, quit. Quit also stops it from starting with Windows; launch it again to undo that.

![The main window](docs/window.png)

## What an update does

1. Windows asks for permission once. This is the only step that needs you.
2. The driver is downloaded from nvidia.com (close to 1 GB).
3. Its signature is checked. A file that is not signed by NVIDIA never runs.
4. NVIDIA's setup runs silently, and never restarts the PC by itself.
5. The installed version is read back, and a notification gives the result.

The warning is shown from step 2 to step 4, and the PC does not go to sleep meanwhile. The screen may flicker
or go black for a few seconds during step 4.

## Good to know

- It installs the certified (WHQL) **Game Ready** driver, with the default components of NVIDIA's silent setup.
  Studio drivers are not offered.
- It never installs a driver on its own: a driver update can close a running game.
- The latest version comes from the services behind NVIDIA's own driver search page. They are not documented:
  if NVIDIA changes them, the daily check fails until this app is updated.
- What is sent to NVIDIA: the model of the card and the Windows generation, as on their search page.
- Only the update itself runs as administrator, in a separate process that ends with it.

Files: settings and logs in `%LOCALAPPDATA%\nVidiaDriverSilentUpdater`, program in
`%LOCALAPPDATA%\Programs\nVidiaDriverSilentUpdater`. Uninstall from *Settings* › *Apps* › *Installed apps*:
the NVIDIA driver stays.

## Development

C# on .NET Framework 4.8, which ships with Windows. The .NET 8 SDK builds it on any system:

```
dotnet build nVidiaDriverSilentUpdater.sln -c Release
```

To publish a release, change `<Version>` in `Directory.Build.props`, add a section to `CHANGELOG.md` and
push to `main`. CI also runs a real driver download and silent setup on a machine without an NVIDIA card,
where that setup must refuse to install.

## License

[MIT](LICENSE). Not affiliated with NVIDIA. NVIDIA, GeForce and the NVIDIA logo are trademarks of NVIDIA
Corporation. The logo's outline comes from [Simple Icons](https://simpleicons.org).
