@echo off
rem Installs the .NET 8 SDK if it is missing, then builds TweakDeck.exe into the publish folder.
rem Double-click this file, or run it from any Command Prompt.
cd /d "%~dp0"

rem The SDK lives in a "sdk" folder. A runtime-only install does not have one.
if exist "%ProgramFiles%\dotnet\sdk" goto usesdk

echo The .NET 8 SDK is missing. Installing it now with winget.
echo Windows may ask for permission. Click Yes.
echo.
where winget >nul 2>&1
if errorlevel 1 goto nowinget
winget install --id Microsoft.DotNet.SDK.8 -e --accept-package-agreements --accept-source-agreements
if not exist "%ProgramFiles%\dotnet\sdk" goto nosdk

:usesdk
set "PATH=%ProgramFiles%\dotnet;%PATH%"

echo.
echo Building TweakDeck. This can take a minute the first time...
if exist publish rmdir /s /q publish
dotnet publish "TweakDeck\TweakDeck.csproj" -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o "publish"
if errorlevel 1 goto failed
if not exist "publish\TweakDeck.exe" goto failed

echo.
echo Done. Your program is here:
echo %~dp0publish\TweakDeck.exe
pause
exit /b 0

:failed
echo.
echo Build failed. Read the errors above, then run build.bat again.
pause
exit /b 1

:nowinget
echo.
echo winget was not found. Install ".NET 8 SDK" from https://dotnet.microsoft.com/download
echo then run build.bat again.
pause
exit /b 1

:nosdk
echo.
echo The SDK install did not finish. Install ".NET 8 SDK" from https://dotnet.microsoft.com/download
echo then run build.bat again.
pause
exit /b 1
