# TweakDeck

Set up a fresh Windows PC. Apply tweaks, install apps, remove Windows bloat, and uninstall programs.

## What it does

- **Presets**: starting points like "Fresh PC basics", "Developer", "Gaming", and "Privacy first".
  Loading one ticks its tweaks and apps so you can review them first.
- **Tweaks**: 20 Windows settings with checkboxes. Ticked means on.
  Apply makes the settings match the boxes. Undo all restores what they were before.
- **Install apps**: pick apps and install them with winget or Chocolatey.
  Each install runs in its own window. Chocolatey is installed for you if it's missing.
- **Uninstall apps**: lists installed programs and runs each one's own uninstaller.
- **Remove Windows bloat**: removes built-in apps like News and Solitaire. Reinstall from the Microsoft Store if you change your mind.

TweakDeck asks for administrator rights when it starts, because installs and some tweaks need them.

## Build

Double-click `build.bat`. It does the following:

1. Finds the .NET SDK. If it's missing, installs .NET 8 SDK with winget.
2. Builds TweakDeck into a single `.exe`.
3. Puts the result in `publish\TweakDeck.exe`.

The first build takes a minute or two. The `.exe` doesn't need .NET installed on the PC it runs on.

If you use Visual Studio instead, open `TweakDeck/TweakDeck.csproj` and press F5. If it won't start, reopen Visual Studio as administrator.

## Notes

- Restart Explorer after tweaks so you can see them. The button is on the Tweaks page.
- Some tweaks only change things for your own account. Others change system settings, which is why the app asks for admin.
- The old C version is in `legacy-c/` for reference.
