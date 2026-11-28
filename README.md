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

You need **Visual Studio 2022** (or newer) with the **.NET desktop development** workload.

1. Open `TweakDeck/TweakDeck.csproj` in Visual Studio.
2. Press **F5** to run it.

If it won't start from Visual Studio, close Visual Studio and open it again as administrator, because the app needs admin rights.

To make a standalone program:

1. Right-click the **TweakDeck** project and choose **Publish**.
2. Pick **Folder**, then **Finish**.
3. In the publish settings, set **Deployment mode** to **Self-contained** and **Target runtime** to **win-x64**. This way the PC doesn't need .NET installed.
4. Click **Publish**, then run `TweakDeck.exe` from the publish folder.

## Notes

- Restart Explorer after tweaks so you can see them. The button is on the Tweaks page.
- Some tweaks only change things for your own account. Others change system settings, which is why the app asks for admin.
- The old C version is still in `legacy-c/` for reference.
