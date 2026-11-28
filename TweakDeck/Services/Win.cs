using System.Diagnostics;

namespace TweakDeck.Services;

// Small helpers for running other programs.
public static class Win
{
    // Runs a program with no window, waits for it, and returns its exit code.
    public static int Run(string file, string args)
    {
        var info = new ProcessStartInfo(file, args) { UseShellExecute = false, CreateNoWindow = true };
        using var process = Process.Start(info);
        process.WaitForExit();
        return process.ExitCode;
    }

    // Runs a program with no window and returns everything it printed.
    public static string Capture(string file, string args)
    {
        var info = new ProcessStartInfo(file, args)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
        };
        using var process = Process.Start(info);
        string text = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return text;
    }

    // Restarts File Explorer so taskbar and registry changes show up.
    public static void RestartExplorer()
    {
        Run("taskkill", "/f /im explorer.exe");
        Process.Start(new ProcessStartInfo("explorer.exe") { UseShellExecute = true });
    }
}
