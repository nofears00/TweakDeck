using System.Diagnostics;
using System.IO;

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
            RedirectStandardError = true,
        };
        using var process = Process.Start(info);
        var errorOutput = process.StandardError.ReadToEndAsync();
        string text = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        string error = errorOutput.GetAwaiter().GetResult().Trim();
        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException(string.IsNullOrWhiteSpace(error)
                ? $"{file} exited with code {process.ExitCode}."
                : error);
        }
        return text;
    }

    // Restarts File Explorer so taskbar and registry changes show up.
    public static void RestartExplorer()
    {
        using var currentProcess = Process.GetCurrentProcess();
        int exitCode = Run("taskkill.exe", $"/f /im explorer.exe /fi \"SESSION eq {currentProcess.SessionId}\"");
        string explorerPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");
        using var explorer = Process.Start(new ProcessStartInfo(explorerPath) { UseShellExecute = true });
        if (exitCode != 0)
            throw new InvalidOperationException($"Taskkill exited with code {exitCode} when stopping Explorer.");
    }
}
