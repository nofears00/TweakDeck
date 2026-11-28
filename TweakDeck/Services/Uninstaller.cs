using System.Diagnostics;
using Microsoft.Win32;

namespace TweakDeck.Services;

public sealed class InstalledProgram
{
    public string DisplayName { get; init; }
    public string Publisher { get; init; }
    public string Version { get; init; }
    public string UninstallCommand { get; init; }
}

public static class Uninstaller
{
    // Reads the programs Windows knows about from the registry.
    public static List<InstalledProgram> ListInstalled()
    {
        var sources = new (RegistryKey Root, string Path)[]
        {
            (Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall"),
            (Registry.LocalMachine, @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall"),
            (Registry.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall"),
        };

        var found = new Dictionary<string, InstalledProgram>(StringComparer.OrdinalIgnoreCase);

        foreach (var (root, path) in sources)
        {
            using var list = root.OpenSubKey(path);
            if (list == null) continue;

            foreach (string subName in list.GetSubKeyNames())
            {
                using var app = list.OpenSubKey(subName);
                if (app == null) continue;

                if (app.GetValue("SystemComponent") is int hidden && hidden == 1) continue;

                string name = app.GetValue("DisplayName") as string;
                string command = app.GetValue("UninstallString") as string;
                if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(command)) continue;
                if (found.ContainsKey(name)) continue;

                found[name] = new InstalledProgram
                {
                    DisplayName = name,
                    Publisher = app.GetValue("Publisher") as string ?? "",
                    Version = app.GetValue("DisplayVersion") as string ?? "",
                    UninstallCommand = command,
                };
            }
        }

        return found.Values.OrderBy(p => p.DisplayName).ToList();
    }

    // Runs the program's own uninstaller and waits until it finishes.
    public static void Run(InstalledProgram program)
    {
        // cmd /c needs the whole command wrapped in quotes when it contains quoted paths.
        var info = new ProcessStartInfo("cmd.exe", "/c \"" + program.UninstallCommand + "\"")
        {
            UseShellExecute = false,
            CreateNoWindow = false,
        };
        using var process = Process.Start(info);
        process.WaitForExit();
        // Windows Installer also uses these codes for success with a restart.
        if (process.ExitCode is not (0 or 1641 or 3010))
            throw new InvalidOperationException($"The uninstaller exited with code {process.ExitCode}.");
    }
}
