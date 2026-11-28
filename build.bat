@echo off
REM Builds XtremeShell Lite with the Microsoft C compiler.
REM Run this from "Developer Command Prompt for VS" so that "cl" is available.

where cl >nul 2>&1
if errorlevel 1 (
    echo The C compiler "cl" was not found.
    echo Open "Developer Command Prompt for VS" from the Start menu and run build.bat there.
    pause
    exit /b 1
)

cl /nologo /W3 /Fe:XtremeShellLite.exe main.c
if errorlevel 1 (
    echo.
    echo Build failed. Read the error messages above.
    pause
    exit /b 1
)

echo.
echo Build succeeded: XtremeShellLite.exe
pause
