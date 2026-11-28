@echo off
rem Build TweakDeck. Run this from Developer Command Prompt for VS.

where cl >nul 2>&1
if errorlevel 1 (
    echo The compiler "cl" was not found.
    echo Open Developer Command Prompt for VS and run build.bat there.
    pause
    exit /b 1
)

cl /nologo /W3 /Fe:TweakDeck.exe main.c /link /SUBSYSTEM:WINDOWS
if errorlevel 1 (
    echo Build failed. See the errors above.
    pause
    exit /b 1
)

echo Built TweakDeck.exe
