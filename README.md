# Caffeine

A tiny Windows 11 tray app that keeps your PC awake. It's on while the app runs and off when you quit.

- **Left-click** the tray cup to show the on/off toggle.
- **Right-click** for *Keep awake* and *Quit Caffeine*.

## Install

You need the .NET 10 SDK:

```powershell
winget install --id Microsoft.DotNet.SDK.10 -e
```

Then build and install:

```powershell
git clone https://github.com/qnumnd/caffeine-tray.git
cd caffeine-tray
powershell -ExecutionPolicy Bypass -File .\tools\publish.ps1
```

This builds into `dist\` and adds **Caffeine** to the Start Menu. Open it with Windows Search.

**Keep the icon visible:** Settings → Personalization → Taskbar → Other system tray icons → turn on **Caffeine**.

**Start with Windows:** copy the Start Menu shortcut into `shell:startup`.

## Update

Run `git pull`, then run `publish.ps1` again.

## Uninstall

Quit Caffeine, delete `%APPDATA%\Microsoft\Windows\Start Menu\Programs\Caffeine.lnk`, then delete the folder.

## Acknowledgements

Inspired by [cttynul/caffeine](https://github.com/cttynul/caffeine), the PowerShell script whose F15-keypress approach this app builds on.

## License

[MIT](LICENSE)
