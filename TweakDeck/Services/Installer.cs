using System.IO;
using System.Diagnostics;
using System.Text;
using TweakDeck.Data;

namespace TweakDeck.Services;

// Builds a batch file that installs the chosen apps, then opens it in a window.
public static class Installer
{
    // Writes the batch file and returns its path.
    public static string WriteScript(IEnumerable<AppDef> apps, bool useChocolatey)
    {
        var sb = new StringBuilder();
        sb.AppendLine("@echo off");
        sb.AppendLine("setlocal");
        sb.AppendLine("title TweakDeck - installing apps");
        sb.AppendLine("set /a installed=0, attention=0, skipped=0");

        if (useChocolatey)
        {
            // If Chocolatey is missing, install it with its official install script.
            sb.AppendLine("where choco >nul 2>&1");
            sb.AppendLine("if not errorlevel 1 goto haschoco");
            sb.AppendLine("echo Chocolatey is not installed yet. Installing it first...");
            sb.AppendLine("powershell -NoProfile -InputFormat None -ExecutionPolicy Bypass -Command \"[System.Net.ServicePointManager]::SecurityProtocol = 3072; iex ((New-Object System.Net.WebClient).DownloadString('https://community.chocolatey.org/install.ps1'))\"");
            sb.AppendLine("set \"PATH=%PATH%;%ALLUSERSPROFILE%\\chocolatey\\bin\"");
            sb.AppendLine("where choco >nul 2>&1");
            sb.AppendLine("if errorlevel 1 (");
            sb.AppendLine("  echo Chocolatey setup failed. No apps were installed.");
            sb.AppendLine("  goto finish");
            sb.AppendLine(")");
            sb.AppendLine(":haschoco");
        }
        else
        {
            sb.AppendLine("where winget >nul 2>&1");
            sb.AppendLine("if errorlevel 1 (");
            sb.AppendLine("  echo Winget is unavailable. Install or update App Installer from the Microsoft Store.");
            sb.AppendLine("  goto finish");
            sb.AppendLine(")");
        }

        foreach (var app in apps)
        {
            if (!useChocolatey)
                sb.AppendLine($"winget install --id {app.Winget} -e --accept-package-agreements --accept-source-agreements");
            else if (app.Choco == null)
            {
                sb.AppendLine($"echo Skipped {app.Name}: no Chocolatey package listed");
                sb.AppendLine("set /a skipped+=1");
                continue;
            }
            else
                sb.AppendLine($"choco install {app.Choco} -y");

            sb.AppendLine("if not \"%errorlevel%\"==\"0\" (");
            sb.AppendLine($"  echo Review the result for {app.Name} above.");
            sb.AppendLine("  set /a attention+=1");
            sb.AppendLine(") else (");
            sb.AppendLine("  set /a installed+=1");
            sb.AppendLine(")");
        }

        sb.AppendLine("echo.");
        sb.AppendLine("echo %installed% completed, %attention% need attention, %skipped% skipped.");
        sb.AppendLine(":finish");
        sb.AppendLine("pause");
        sb.AppendLine("del \"%~f0\"");

        string path = Path.Combine(Path.GetTempPath(), $"tweakdeck-{Guid.NewGuid():N}.bat");
        using var file = new FileStream(path, FileMode.CreateNew);
        using var writer = new StreamWriter(file);
        writer.Write(sb.ToString());
        return path;
    }

    public static void Open(string scriptPath)
    {
        Process.Start(new ProcessStartInfo(scriptPath) { UseShellExecute = true });
    }
}
