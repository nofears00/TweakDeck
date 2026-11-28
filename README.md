# TweakDeck

Set up a fresh Windows PC. Apply tweaks, install apps, remove Windows bloat, and uninstall programs.

## What it does

- **Tweaks**: Toggle Windows settings and review the pending list. Choose **Apply tweaks** to save
  the changes and automatically restart File Explorer. **Undo tweaks** restores the previous settings.
- **Search and filters**: press Ctrl+F on any page or pick a tweak category. Pending changes and app
  selections stay queued when you filter them out of view.
- **Install apps**: queue apps for winget or Chocolatey and see the results in the install window.
  Chocolatey is installed for you if it's missing.
- **Uninstall apps**: runs each program's own uninstaller, shows results, and refreshes the list.
- **Windows apps**: removes selected built-in apps like News and Solitaire for all users on the PC.

TweakDeck asks for administrator rights when it starts, because installs and some tweaks need them.

## Build

Double-click `build.bat`. It does the following:

1. Finds the .NET SDK. If it's missing, installs .NET 8 SDK with winget.
2. Builds TweakDeck into a single `.exe`.
3. Puts the result in `publish\TweakDeck.exe`.

The first build takes a minute or two. The `.exe` doesn't need .NET installed on the PC it runs on.

If you use Visual Studio instead, open `TweakDeck/TweakDeck.csproj` and press F5. If it won't start, reopen Visual Studio as administrator.

## Notes

- Use **Restart Explorer** after undoing tweaks if Windows still shows the applied settings.
- Some tweaks only change things for your own account. Others change system settings, which is why the app asks for admin.
