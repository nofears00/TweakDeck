namespace TweakDeck.Data;

public sealed class AppDef
{
    public string Name { get; init; }
    public string Category { get; init; }
    public string Winget { get; init; }
    public string Choco { get; init; }   // null when there is no Chocolatey package listed
}

public static class AppCatalog
{
    public static readonly AppDef[] All =
    {
        new() { Name = "Brave", Category = "Browsers", Winget = "Brave.Brave", Choco = "brave" },
        new() { Name = "Google Chrome", Category = "Browsers", Winget = "Google.Chrome", Choco = "googlechrome" },
        new() { Name = "Firefox", Category = "Browsers", Winget = "Mozilla.Firefox", Choco = "firefox" },

        new() { Name = "VS Code", Category = "Dev", Winget = "Microsoft.VisualStudioCode", Choco = "vscode" },
        new() { Name = "VSCodium", Category = "Dev", Winget = "VSCodium.VSCodium", Choco = "vscodium" },
        new() { Name = "Git", Category = "Dev", Winget = "Git.Git", Choco = "git" },
        new() { Name = "Python 3", Category = "Dev", Winget = "Python.Python.3.12", Choco = "python312" },
        new() { Name = "Node.js LTS", Category = "Dev", Winget = "OpenJS.NodeJS.LTS", Choco = "nodejs-lts" },
        new() { Name = "Windows Terminal", Category = "Dev", Winget = "Microsoft.WindowsTerminal", Choco = "microsoft-windows-terminal" },
        new() { Name = "GitHub Desktop", Category = "Dev", Winget = "GitHub.GitHubDesktop", Choco = "github-desktop" },

        new() { Name = "7-Zip", Category = "Tools", Winget = "7zip.7zip", Choco = "7zip" },
        new() { Name = "Notepad++", Category = "Tools", Winget = "Notepad++.Notepad++", Choco = "notepadplusplus" },
        new() { Name = "PowerToys", Category = "Tools", Winget = "Microsoft.PowerToys", Choco = "powertoys" },
        new() { Name = "Everything", Category = "Tools", Winget = "voidtools.Everything", Choco = "everything" },
        new() { Name = "qBittorrent", Category = "Tools", Winget = "qBittorrent.qBittorrent", Choco = "qbittorrent" },
        new() { Name = "ShareX", Category = "Tools", Winget = "ShareX.ShareX", Choco = "sharex" },
        new() { Name = "Rufus", Category = "Tools", Winget = "Rufus.Rufus", Choco = "rufus" },

        new() { Name = "VLC media player", Category = "Media", Winget = "VideoLAN.VLC", Choco = "vlc" },
        new() { Name = "Spotify", Category = "Media", Winget = "Spotify.Spotify", Choco = "spotify" },
        new() { Name = "OBS Studio", Category = "Media", Winget = "OBSProject.OBSStudio", Choco = "obs-studio" },
        new() { Name = "Audacity", Category = "Media", Winget = "Audacity.Audacity", Choco = "audacity" },

        new() { Name = "Steam", Category = "Gaming", Winget = "Valve.Steam", Choco = "steam" },
        new() { Name = "Epic Games Launcher", Category = "Gaming", Winget = "EpicGames.EpicGamesLauncher", Choco = "epicgameslauncher" },
        new() { Name = "Discord", Category = "Chat", Winget = "Discord.Discord", Choco = "discord" },
    };
}
