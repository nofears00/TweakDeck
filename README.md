# TweakDeck

A small Windows setup tool written in C. Tick the tweaks or apps you want, then click the button.

## Tweaks

Checked means on, unchecked means off. Click **Apply** to make the settings match the boxes.
Click **Restart Explorer** to see the changes right away.

**Undo all** puts every changed setting back to how it was before TweakDeck touched it.

Tweaks only change your own user account, so no admin rights are needed.
Original values are saved in `tweakdeck_backup.txt`, next to the program.

## Apps

Choose **Winget** or **Chocolatey**, tick the apps, and click **Install checked**.
A window opens and runs the install commands, so you can follow each one.

- Winget comes with Windows 11. On Windows 10 it comes with the App Installer from the Microsoft Store.
- Chocolatey must be installed first. See https://chocolatey.org/install
- Chocolatey installs need admin rights, so Windows will ask for permission.

## Build

You need Visual Studio with the **Desktop development with C++** workload.

Open **Developer Command Prompt for VS** in the project folder and run:

    build.bat

This creates `TweakDeck.exe`.

Using a Visual Studio project instead: create an **Empty Project (C++)**, add `main.c`,
then open **Project Properties > Linker > System** and set **SubSystem** to **Windows (/SUBSYSTEM:WINDOWS)**.

## Notes

- Restarting Explorer closes the taskbar and folder windows for a moment.
- If something looks wrong, click **Undo all**.
