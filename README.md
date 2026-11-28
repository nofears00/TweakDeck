# TweakDeck

Set up a fresh Windows PC. Apply tweaks, install apps, remove Windows bloat, and uninstall programs.

## What it does

- **Tweaks**: Toggle Windows settings and review the pending list. Choose **Apply tweaks** to save
  the changes and automatically restart File Explorer. **Undo tweaks** restores the previous settings.
- **Search and filters**: press Ctrl+F on any page or pick a tweak category. Pending changes and app
  selections stay queued when you filter them out of view.
- **Install apps**: queue apps for WinGet or Chocolatey and see progress and results in TweakDeck.
  Chocolatey is installed for you if it's missing.
- **Uninstall apps**: runs each program's own uninstaller, shows results, and refreshes the list.
- **Windows apps**: removes selected built-in apps like News and Solitaire for all users on the PC.

TweakDeck asks for administrator rights when it starts, because installs and some tweaks need them.

## Setup, portable builds, and updates

Download the Windows x64 installer or portable ZIP from [tweakdeck.nofears.hu](https://tweakdeck.nofears.hu/).

Run `TweakDeck-Setup.exe` for a Start menu shortcut and Windows uninstall entry, or extract
`TweakDeck-Portable.zip` and run `TweakDeck.exe`. Both builds check for updates at launch and offer
a manual **Check for updates** button. After you approve an update, TweakDeck verifies the signed
release and download checksum, applies the update in the background, and reopens. Installed
builds use silent Setup. Portable builds replace the executable in its current folder.

## Setup files

Use **Save setup** on the Tweaks or Install apps page to save pending tweak directions and selected
apps into one `.tweakdeck.json` file. **Load setup** adds supported entries to their queues for review,
with unavailable entries skipped. Review the Tweaks and Install apps queues before running either.
Sample configs you can load directly:

- [Everyday](configs/Everyday.tweakdeck.json) pairs file and privacy tweaks with Firefox, 7-Zip, VLC, LocalSend, and SumatraPDF.
- [Creator](configs/Creator.tweakdeck.json) queues OBS Studio, Audacity, HandBrake, Krita, and ShareX.
- [Developer](configs/Developer.tweakdeck.json) queues Git, VS Code, Terminal, PowerShell, Python, and Node.js LTS.

Use WinGet for configs that contain WinGet-only apps.

## Build

Double-click `build.bat`. It does the following:

1. Finds the .NET SDK. If it's missing, installs .NET 8 SDK with winget.
2. Builds TweakDeck into a single `.exe`.
3. Puts the result in `publish\TweakDeck.exe`.

The first build takes a minute or two. The `.exe` doesn't need .NET installed on the PC it runs on.

If you use Visual Studio instead, open `TweakDeck/TweakDeck.csproj` and press F5. If it won't start, reopen Visual Studio as administrator.

To build both distribution packages with PowerShell 7 and Inno Setup, run
`pwsh -File installer/Build-Release.ps1 -IsccPath "C:\path\to\ISCC.exe"`.
For an update, increase both version properties in the project and use
`installer/New-UpdateManifest.ps1` with the offline signing key encrypted for the release account.
Upload the versioned installer and ZIP, for example `TweakDeck-Setup-0.1.0.1.exe` and
`TweakDeck-Portable-0.1.0.1.zip`, then publish `latest.json` last.

## Notes

- Use **Restart Explorer** after undoing tweaks if Windows still shows the applied settings.
- Some tweaks only change things for your own account. Others change system settings, which is why the app asks for admin.
