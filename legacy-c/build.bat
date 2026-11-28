@echo off
rem Build TweakDeck. Double-click this file, or run it from any Command Prompt.

where cl >nul 2>&1
if not errorlevel 1 goto build

rem Not set up yet: find Visual Studio and load its compiler settings.
set "VSWHERE=%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe"
if not exist "%VSWHERE%" goto nocompiler

set "VSPATH="
"%VSWHERE%" -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath > "%TEMP%\tweakdeck_vs.txt"
set /p VSPATH=<"%TEMP%\tweakdeck_vs.txt"
if not defined VSPATH goto nocompiler

call "%VSPATH%\VC\Auxiliary\Build\vcvars64.bat" >nul
where cl >nul 2>&1
if errorlevel 1 goto nocompiler

:build
cl /nologo /W3 /Fe:TweakDeck.exe main.c /link /SUBSYSTEM:WINDOWS
if errorlevel 1 goto failed

echo.
echo Built TweakDeck.exe
pause
exit /b 0

:failed
echo.
echo Build failed. See the errors above.
pause
exit /b 1

:nocompiler
echo.
echo Visual Studio with the C++ tools was not found.
echo Install it from the Visual Studio Installer with the "Desktop development with C++" workload.
pause
exit /b 1
