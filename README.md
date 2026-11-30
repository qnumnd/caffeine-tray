# Caffeine

A tiny Windows 11 tray app that keeps your PC awake. It's on while the app runs and off when you quit.

<p>
  <img src="docs/flyout-on.png" alt="Caffeine on" width="380">
  <img src="docs/flyout-off.png" alt="Caffeine off" width="380">
</p>

- **Left-click** the tray cup to show the on/off toggle.
- **Right-click** for *Keep awake* and *Quit Caffeine*.

## Install

### Option 1: Portable (no setup)

1. Download `Caffeine-<version>-portable-win-x64.zip` from [Releases](https://github.com/qnumnd/caffeine-tray/releases/latest).
2. Unzip it anywhere and run `Caffeine\Caffeine.exe`.

Everything the app needs is in the zip, so you don't have to install .NET. To remove it, delete the folder.

### Option 2: Full install (from source)

This builds the app and adds **Caffeine** to the Start Menu, so you can open it with Windows Search. You need the .NET 10 SDK:

```powershell
winget install --id Microsoft.DotNet.SDK.10 -e
git clone https://github.com/qnumnd/caffeine-tray.git
cd caffeine-tray
powershell -ExecutionPolicy Bypass -File .\tools\publish.ps1
```

- **Update:** run `git pull`, then run `publish.ps1` again.
- **Uninstall:** quit Caffeine, delete `%APPDATA%\Microsoft\Windows\Start Menu\Programs\Caffeine.lnk`, then delete the folder.

### Tips

- **Keep the icon visible:** Settings → Personalization → Taskbar → Other system tray icons → turn on **Caffeine**.
- **Start with Windows:** put a shortcut to `Caffeine.exe` in `shell:startup`.

## Acknowledgements

Inspired by [cttynul/caffeine](https://github.com/cttynul/caffeine), the PowerShell script whose F15-keypress approach this app builds on.

## License

[MIT](LICENSE)
