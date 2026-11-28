namespace TweakDeck.Data;

// A starting point for a fresh install. The names must match the names in Tweaks and AppCatalog.
public sealed class Preset
{
    public string Name { get; init; }
    public string Description { get; init; }
    public string[] TweakNames { get; init; }
    public string[] AppNames { get; init; }
}

public static class Presets
{
    public static readonly Preset[] All =
    {
        new()
        {
            Name = "Fresh PC basics",
            Description = "Visible file names, dark mode, a tidier taskbar, and the everyday apps.",
            TweakNames = new[]
            {
                "Show file extensions", "Show hidden files", "Dark mode for apps", "Dark mode for Windows",
                "Hide Widgets button", "Hide Chat button", "Hide Task View button", "Turn off advertising ID",
            },
            AppNames = new[] { "Brave", "7-Zip", "Notepad++", "VLC media player", "Everything", "PowerToys" },
        },
        new()
        {
            Name = "Developer",
            Description = "Code editor, Git, runtimes, a terminal, and file settings developers want.",
            TweakNames = new[]
            {
                "Show file extensions", "Show hidden files", "Open Explorer to This PC", "Long file paths",
                "Dark mode for apps", "Dark mode for Windows",
            },
            AppNames = new[] { "VS Code", "Git", "Python 3", "Node.js LTS", "Windows Terminal", "GitHub Desktop", "7-Zip" },
        },
        new()
        {
            Name = "Gaming",
            Description = "Game Mode on, a solid taskbar, and the usual launchers and chat.",
            TweakNames = new[] { "Game Mode", "Turn off transparency effects", "Dark mode for Windows" },
            AppNames = new[] { "Steam", "Epic Games Launcher", "Discord", "OBS Studio", "Spotify" },
        },
        new()
        {
            Name = "Privacy first",
            Description = "Turns off ad tracking, web results in Start search, and activity history.",
            TweakNames = new[]
            {
                "Turn off advertising ID", "Turn off Bing in Start search",
                "Turn off activity history", "Limit telemetry to Basic",
            },
            AppNames = new[] { "Brave", "Firefox", "Everything" },
        },
    };
}
