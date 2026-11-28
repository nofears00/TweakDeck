@echo off
rem Builds TweakDeck.exe into the publish folder.
rem Double-click this file, or run it from any Command Prompt.
cd /d "%~dp0"

where dotnet >nul 2>&1
if not errorlevel 1 goto build

rem Visual Studio installs the SDK here but doesn't always add it to PATH.
if not exist "%ProgramFiles%\dotnet\dotnet.exe" goto installsdk
set "PATH=%ProgramFiles%\dotnet;%PATH%"
goto build

:installsdk
echo The .NET SDK was not found. Installing .NET 8 SDK with winget...
where winget >nul 2>&1
if errorlevel 1 goto nosdk
winget install --id Microsoft.DotNet.SDK.8 -e --accept-package-agreements --accept-source-agreements
if not exist "%ProgramFiles%\dotnet\dotnet.exe" goto nosdk
set "PATH=%ProgramFiles%\dotnet;%PATH%"

:build
echo.
echo Building TweakDeck. This can take a minute the first time...
dotnet publish "TweakDeck\TweakDeck.csproj" -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o "publish"
if errorlevel 1 goto failed

echo.
echo Done. Your program is here:
echo %~dp0publish\TweakDeck.exe
pause
exit /b 0

:failed
echo.
echo Build failed. Read the errors above.
pause
exit /b 1

:nosdk
echo.
echo Could not find the .NET SDK. Install ".NET 8 SDK" from https://dotnet.microsoft.com/download
echo then run build.bat again.
pause
exit /b 1
