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
        sb.AppendLine("title TweakDeck - installing apps");

        if (useChocolatey)
        {
            // If Chocolatey is missing, install it with its official install script.
            sb.AppendLine("where choco >nul 2>&1");
            sb.AppendLine("if not errorlevel 1 goto haschoco");
            sb.AppendLine("echo Chocolatey is not installed yet. Installing it first...");
            sb.AppendLine("powershell -NoProfile -InputFormat None -ExecutionPolicy Bypass -Command \"[System.Net.ServicePointManager]::SecurityProtocol = 3072; iex ((New-Object System.Net.WebClient).DownloadString('https://community.chocolatey.org/install.ps1'))\"");
            sb.AppendLine("set \"PATH=%PATH%;%ALLUSERSPROFILE%\\chocolatey\\bin\"");
            sb.AppendLine(":haschoco");
        }

        foreach (var app in apps)
        {
            if (!useChocolatey)
                sb.AppendLine($"winget install --id {app.Winget} -e --accept-package-agreements --accept-source-agreements");
            else if (app.Choco == null)
                sb.AppendLine($"echo Skipped {app.Name}: no Chocolatey package listed");
            else
                sb.AppendLine($"choco install {app.Choco} -y");
        }

        sb.AppendLine("echo.");
        sb.AppendLine("echo All done. You can close this window.");
        sb.AppendLine("pause");

        string path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "tweakdeck_install.bat");
        File.WriteAllText(path, sb.ToString());
        return path;
    }

    public static void Open(string scriptPath)
    {
        Process.Start(new ProcessStartInfo(scriptPath) { UseShellExecute = true });
    }
}
