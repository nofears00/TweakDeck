# XtremeShell Lite

A small Windows tweak tool written in C. It runs in a console window and
switches a few Windows settings on and off.

> **Status:** early version, private. Only three settings for now.

## What it does

| # | Setting | What it changes |
|---|---------|-----------------|
| 1 | Show file extensions | Shows `.txt`, `.exe` and other endings in File Explorer |
| 2 | Show hidden files | Shows files marked as hidden |
| 3 | Dark mode for apps | Switches apps to the dark theme |

- Changes only apply to **your user account**. No administrator rights needed.
- Before a setting is changed, its original value is saved to `xtreme_backup.txt`
  next to the program.
- Press **U** to undo everything. The original values are restored from that file.

## Requirements

- Windows 10 or 11
- Visual Studio with the **Desktop development with C++** workload
  (or any other C compiler that targets Windows, such as MinGW)

## How to build

### Option A: build.bat (easiest)

1. Open **Developer Command Prompt for VS** from the Start menu.
2. Go to the project folder:
   ```bat
   cd path\to\XtremeShellLite
   ```
3. Run:
   ```bat
   build.bat
   ```
4. If it works, you get `XtremeShellLite.exe`.

### Option B: command line by hand

From the same Developer Command Prompt:

```bat
cl /nologo /W3 /Fe:XtremeShellLite.exe main.c
```

### Option C: Visual Studio project

1. Open Visual Studio and choose **Create a new project**.
2. Pick **Empty Project** (C++), name it `XtremeShellLite`, then click **Create**.
3. In Solution Explorer, right-click **Source Files** and choose
   **Add > New Item**. Pick **C++ File**, name it `main.c`, and click **Add**.
   (The `.c` ending makes Visual Studio compile it as C.)
4. Replace the contents with the code from `main.c` and save.
5. Set the build to **Debug** and **x64** at the top.
6. Press **Ctrl+F5** to build and run.

## How to use

1. Start `XtremeShellLite.exe`.
2. Type a number (`1`, `2` or `3`) to switch that setting on or off.
3. Press **R** to restart Explorer so the change shows up.
4. Press **U** to undo all changes.
5. Press **0** to exit.

## Safety

- Only change settings you understand. Every change is saved to a backup first.
- If something looks wrong, run the program and press **U**, or delete
  `xtreme_backup.txt` after you have undone everything.
- Restarting Explorer briefly closes the taskbar and open folder windows.

## Project files

| File | Purpose |
|------|---------|
| `main.c` | The whole program |
| `build.bat` | Builds the program with the Microsoft C compiler |
| `README.md` | This file |
| `.gitignore` | Stops build files and the backup file from being uploaded |

## Ideas for next steps

- Remove preinstalled Windows apps
- Turn off telemetry (Windows data collection)
- Save and load presets to apply the same settings on another PC
- Show a list of installed apps
