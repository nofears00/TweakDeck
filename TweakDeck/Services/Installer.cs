using System.IO;
using TweakDeck.Data;

namespace TweakDeck.Services;

public static class Installer
{
    public static string Prepare(bool useChocolatey)
    {
        if (!useChocolatey)
        {
            if (Win.Run("where.exe", "winget.exe") != 0)
                throw new InvalidOperationException("Install or update App Installer from the Microsoft Store.");
            return "winget.exe";
        }

        if (Win.Run("where.exe", "choco.exe") == 0)
            return "choco.exe";

        string chocolateyRoot = Environment.GetEnvironmentVariable("ChocolateyInstall");
        if (string.IsNullOrWhiteSpace(chocolateyRoot))
            chocolateyRoot = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "chocolatey");

        string choco = Path.Combine(chocolateyRoot, "bin", "choco.exe");
        if (File.Exists(choco))
            return choco;

        Win.Capture("powershell.exe", "-NoProfile -NonInteractive -ExecutionPolicy Bypass -Command \"[System.Net.ServicePointManager]::SecurityProtocol = 3072; iex ((New-Object System.Net.WebClient).DownloadString('https://community.chocolatey.org/install.ps1'))\"");
        if (!File.Exists(choco))
            throw new InvalidOperationException("Chocolatey setup did not produce choco.exe.");

        return choco;
    }

    public static int Install(string manager, AppDef app, bool useChocolatey)
    {
        string arguments = useChocolatey
            ? $"install {app.Choco} --yes --no-progress"
            : $"install --id {app.Winget} --exact --silent --disable-interactivity --accept-package-agreements --accept-source-agreements";
        return Win.Run(manager, arguments);
    }
}
