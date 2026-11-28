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

        new() { Name = "Vivaldi", Category = "Browsers", Winget = "Vivaldi.Vivaldi" },
        new() { Name = "Opera", Category = "Browsers", Winget = "Opera.Opera" },
        new() { Name = "LibreWolf", Category = "Browsers", Winget = "LibreWolf.LibreWolf" },
        new() { Name = "Visual Studio Community", Category = "Dev", Winget = "Microsoft.VisualStudio.2022.Community" },
        new() { Name = "PowerShell", Category = "Dev", Winget = "Microsoft.PowerShell" },
        new() { Name = ".NET 8 SDK", Category = "Dev", Winget = "Microsoft.DotNet.SDK.8" },
        new() { Name = "JetBrains Toolbox", Category = "Dev", Winget = "JetBrains.Toolbox" },
        new() { Name = "Docker Desktop", Category = "Dev", Winget = "Docker.DockerDesktop" },
        new() { Name = "Postman", Category = "Dev", Winget = "Postman.Postman" },
        new() { Name = "JetBrains Mono Nerd Font", Category = "Dev", Winget = "DEVCOM.JetBrainsMonoNerdFont" },
        new() { Name = "WinSCP", Category = "Tools", Winget = "WinSCP.WinSCP" },
        new() { Name = "LocalSend", Category = "Tools", Winget = "LocalSend.LocalSend" },
        new() { Name = "Process Explorer", Category = "Tools", Winget = "Microsoft.Sysinternals.ProcessExplorer" },
        new() { Name = "Autoruns", Category = "Tools", Winget = "Microsoft.Sysinternals.Autoruns" },
        new() { Name = "WizTree", Category = "Tools", Winget = "AntibodySoftware.WizTree" },
        new() { Name = "CrystalDiskInfo", Category = "Tools", Winget = "CrystalDewWorld.CrystalDiskInfo" },
        new() { Name = "HandBrake", Category = "Media", Winget = "HandBrake.HandBrake" },
        new() { Name = "FFmpeg", Category = "Media", Winget = "Gyan.FFmpeg" },
        new() { Name = "Jellyfin Media Player", Category = "Media", Winget = "Jellyfin.JellyfinMediaPlayer" },
        new() { Name = "GIMP", Category = "Creative", Winget = "GIMP.GIMP.3" },
        new() { Name = "Krita", Category = "Creative", Winget = "KDE.Krita" },
        new() { Name = "Blender", Category = "Creative", Winget = "BlenderFoundation.Blender" },
        new() { Name = "Inkscape", Category = "Creative", Winget = "Inkscape.Inkscape" },
        new() { Name = "ImageMagick", Category = "Creative", Winget = "ImageMagick.ImageMagick" },
        new() { Name = "Telegram Desktop", Category = "Chat", Winget = "Telegram.TelegramDesktop" },
        new() { Name = "SumatraPDF", Category = "Productivity", Winget = "SumatraPDF.SumatraPDF" },
        new() { Name = "Notion", Category = "Productivity", Winget = "Notion.Notion" },
        new() { Name = "LibreOffice", Category = "Productivity", Winget = "TheDocumentFoundation.LibreOffice" },
        new() { Name = "Obsidian", Category = "Productivity", Winget = "Obsidian.Obsidian" },
        new() { Name = "Playnite", Category = "Gaming", Winget = "Playnite.Playnite" },
        new() { Name = "Prism Launcher", Category = "Gaming", Winget = "PrismLauncher.PrismLauncher" },
        new() { Name = "Ubisoft Connect", Category = "Gaming", Winget = "Ubisoft.Connect" },
        new() { Name = "GOG Galaxy", Category = "Gaming", Winget = "GOG.Galaxy" },
    };
}
