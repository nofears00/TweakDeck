# TweakDeck

Change a few Windows settings from a console menu.

## Settings

- Show file extensions
- Show hidden files
- Dark mode for apps

Only your own user account is changed, so no admin rights are needed.
Before each change, the original value is saved to `tweakdeck_backup.txt`.
Press **U** in the menu to restore everything.

## Build

You need Visual Studio with the **Desktop development with C++** workload.

Open **Developer Command Prompt for VS**, go to the project folder, and run:

    build.bat

This creates `TweakDeck.exe`.

To compile without the script:

    cl /nologo /W3 /Fe:TweakDeck.exe main.c

## Use

Run `TweakDeck.exe`. Type a number to flip a setting, then press **R** to restart
Explorer so the change shows. Press **U** to undo everything, or **0** to exit.

Restarting Explorer closes the taskbar and open folder windows for a moment.
