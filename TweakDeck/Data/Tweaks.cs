using Microsoft.Win32;
using System.Text.Json;
using TweakDeck.Services;

namespace TweakDeck.Data;

// A switch that is either on or off. "On" is what a ticked box means.
public sealed class TweakDef
{
    public string Name { get; init; }
    public string Description { get; init; }
    public string Category { get; init; }
    public Func<bool> IsOn { get; init; }
    public Action<bool> Set { get; init; }
    public Func<JsonElement> CaptureOriginal { get; init; }
    public Action<JsonElement> RestoreOriginal { get; init; }
    public int MinimumWindowsBuild { get; init; }
}

public static class Tweaks
{
    private const string ExplorerKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";
    private const string PersonalizeKey = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
    private const string SearchKey = @"Software\Microsoft\Windows\CurrentVersion\Search";
    private const string AdvertisingKey = @"Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo";
    private const string GameBarKey = @"Software\Microsoft\GameBar";
    private const string ClassicMenuKey = @"Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}";
    private const string PolicySystemKey = @"SOFTWARE\Policies\Microsoft\Windows\System";
    private const string PolicyDataKey = @"SOFTWARE\Policies\Microsoft\Windows\DataCollection";
    private const string ExplorerPolicyKey = @"Software\Policies\Microsoft\Windows\Explorer";
    private const string ExplorerRestrictionsKey = @"Software\Microsoft\Windows\CurrentVersion\Policies\Explorer";
    private const string FileSystemKey = @"SYSTEM\CurrentControlSet\Control\FileSystem";
    private const string PowerKey = @"SYSTEM\CurrentControlSet\Control\Power";

    public static readonly TweakDef[] All =
    {
        // Files
        Dword("Show file extensions", "Show .txt, .exe and other endings in File Explorer", "Files",
              Registry.CurrentUser, ExplorerKey, "HideFileExt", on: 0, off: 1),
        Dword("Show hidden files", "Show files and folders marked as hidden", "Files",
              Registry.CurrentUser, ExplorerKey, "Hidden", on: 1, off: 2),
        Dword("Open Explorer to This PC", "File Explorer opens on This PC instead of Home", "Files",
              Registry.CurrentUser, ExplorerKey, "LaunchTo", on: 1, off: 2),
        ClassicMenu(),
        Dword("Hide cloud storage tips", "Hide sync-provider messages in File Explorer", "Files",
              Registry.CurrentUser, ExplorerKey, "ShowSyncProviderNotifications", on: 0, off: 1),
        Dword("Reopen folders at sign-in", "Restore the File Explorer windows you had open when you signed out", "Files",
              Registry.CurrentUser, ExplorerKey, "PersistBrowsers", on: 1, off: 0),
        Dword("Show file type on thumbnails", "Add a file-type icon to File Explorer thumbnails", "Files",
              Registry.CurrentUser, ExplorerKey, "ShowTypeOverlay", on: 1, off: 0, defaultValue: 1),
        Dword("Confirm file deletion", "Ask before moving files to the Recycle Bin", "Files",
              Registry.CurrentUser, ExplorerRestrictionsKey, "ConfirmFileDelete", on: 1, off: 0),
        Dword("Use icons on network folders", "Skip thumbnail previews when browsing shared folders", "Files",
              Registry.CurrentUser, ExplorerRestrictionsKey, "DisableThumbnailsOnNetworkFolders", on: 1, off: 0),
        Dword("Skip thumbnail cache on network shares", "Prevent Explorer from creating Thumbs.db files on shared folders", "Files",
              Registry.CurrentUser, ExplorerPolicyKey, "DisableThumbsDBOnNetworkFolders", on: 1, off: 0),
        Dword("Use icons instead of thumbnails", "Display file icons in local and network folders", "Files",
              Registry.CurrentUser, ExplorerRestrictionsKey, "DisableThumbnails", on: 1, off: 0),
        Dword("Hide new app association alerts", "Skip alerts when an installed app can open a known file type", "Files",
              Registry.LocalMachine, ExplorerPolicyKey, "NoNewAppAlert", on: 1, off: 0),

        // Taskbar
        Dword("Centered taskbar icons", "Windows 11 style: icons sit in the middle", "Taskbar",
              Registry.CurrentUser, ExplorerKey, "TaskbarAl", on: 1, off: 0),
        Dword("Hide Task View button", "Remove the Task View button from the taskbar", "Taskbar",
              Registry.CurrentUser, ExplorerKey, "ShowTaskViewButton", on: 0, off: 1),
        Dword("Hide taskbar search box", "Remove the search box from the taskbar", "Taskbar",
              Registry.CurrentUser, SearchKey, "SearchboxTaskbarMode", on: 0, off: 2),
        Dword("Hide Widgets button", "Remove the Widgets button from the taskbar", "Taskbar",
              Registry.CurrentUser, ExplorerKey, "TaskbarDa", on: 0, off: 1),
        Dword("Hide Chat button", "Remove the Chat button from the taskbar", "Taskbar",
              Registry.CurrentUser, ExplorerKey, "TaskbarMn", on: 0, off: 1),
        Dword("Show clock seconds", "Show seconds in the system tray clock", "Taskbar",
              Registry.CurrentUser, ExplorerKey, "ShowSecondsInSystemClock", on: 1, off: 0),
        Dword("Hide app badges", "Hide notification badges on taskbar buttons", "Taskbar",
              Registry.CurrentUser, ExplorerKey, "TaskbarBadges", on: 0, off: 1),
        Dword("Enable taskbar End task", "Add End task to the right-click menu for running apps", "Taskbar",
              Registry.CurrentUser, ExplorerKey + @"\TaskbarDeveloperSettings", "TaskbarEndTask",
              on: 1, off: 0, minimumWindowsBuild: 22631),

        // Look
        Dword("Dark mode for apps", "Apps use the dark theme", "Look",
              Registry.CurrentUser, PersonalizeKey, "AppsUseLightTheme", on: 0, off: 1),
        Dword("Dark mode for Windows", "Taskbar, Start menu and system windows go dark", "Look",
              Registry.CurrentUser, PersonalizeKey, "SystemUsesLightTheme", on: 0, off: 1),
        Dword("Turn off transparency effects", "Makes the taskbar and Start menu solid (can help slower PCs)", "Look",
              Registry.CurrentUser, PersonalizeKey, "EnableTransparency", on: 0, off: 1),
        Dword("Turn off title bar shake", "Keep other windows open when you shake a window by its title bar", "Look",
              Registry.CurrentUser, ExplorerPolicyKey, "NoWindowMinimizingShortcuts", on: 1, off: 0),

        // Privacy
        Dword("Turn off advertising ID", "Stops apps from using an advertising tracking ID", "Privacy",
              Registry.CurrentUser, AdvertisingKey, "Enabled", on: 0, off: 1),
        Dword("Turn off Bing in Start search", "Start menu search only looks on this PC", "Privacy",
              Registry.CurrentUser, SearchKey, "BingSearchEnabled", on: 0, off: 1),
        Dword("Hide recent items", "Hide recent files in Start, File Explorer Home, and jump lists", "Privacy",
              Registry.CurrentUser, ExplorerKey, "Start_TrackDocs", on: 0, off: 1),
        Dword("Stop saving Explorer searches", "Turn off recent-query suggestions and stop recording new queries", "Privacy",
              Registry.CurrentUser, ExplorerPolicyKey, "DisableSearchBoxSuggestions", on: 1, off: 0),
        Dword("Stop recording recent documents", "Prevent Windows from adding newly opened documents to Recent Items", "Privacy",
              Registry.CurrentUser, ExplorerRestrictionsKey, "NoRecentDocsHistory", on: 1, off: 0),
        Dword("Hide Start account prompts", "Hide account notifications in the Start menu", "Privacy",
              Registry.CurrentUser, ExplorerKey, "Start_AccountNotifications",
              on: 0, off: 1, minimumWindowsBuild: 22631),
        Dword("Turn off activity history", "Stops Windows keeping a timeline of what you do", "Privacy",
              Registry.LocalMachine, PolicySystemKey, "PublishUserActivities", on: 0, off: 1),
        Dword("Limit telemetry to Basic", "Send only basic diagnostic data to Microsoft", "Privacy",
              Registry.LocalMachine, PolicyDataKey, "AllowTelemetry", on: 1, off: 3),

        // Performance
        Dword("Game Mode", "Lets Windows favor the game you are playing", "Performance",
              Registry.CurrentUser, GameBarKey, "AutoGameModeEnabled", on: 1, off: 0),
        Dword("Long file paths", "Allow paths longer than 260 characters (fixes some installers)", "Performance",
              Registry.LocalMachine, FileSystemKey, "LongPathsEnabled", on: 1, off: 0),
        Hibernation(),
    };

    // A registry DWORD that is "on" when it holds one number and "off" when it holds another.
    private static TweakDef Dword(string name, string description, string category,
                                  RegistryKey root, string subkey, string valueName, int on, int off,
                                  int? defaultValue = null, int minimumWindowsBuild = 0)
    {
        return new TweakDef
        {
            Name = name,
            Description = description,
            Category = category,
            MinimumWindowsBuild = minimumWindowsBuild,
            IsOn = () => (ReadDword(root, subkey, valueName) ?? defaultValue) == on,
            Set = turnOn => WriteDword(root, subkey, valueName, turnOn ? on : off),
            CaptureOriginal = () => JsonSerializer.SerializeToElement(ReadDword(root, subkey, valueName)),
            RestoreOriginal = original =>
            {
                if (original.ValueKind == JsonValueKind.Null)
                {
                    using var key = root.OpenSubKey(subkey, writable: true);
                    key?.DeleteValue(valueName, throwOnMissingValue: false);
                }
                else
                {
                    WriteDword(root, subkey, valueName, original.GetInt32());
                }
            },
        };
    }

    private static int? ReadDword(RegistryKey root, string subkey, string valueName)
    {
        using var key = root.OpenSubKey(subkey);
        return key?.GetValue(valueName) is int value ? (int?)value : null;
    }

    private static void WriteDword(RegistryKey root, string subkey, string valueName, int data)
    {
        using var key = root.CreateSubKey(subkey);
        key.SetValue(valueName, data, RegistryValueKind.DWord);
    }

    // The Windows 11 classic right-click menu. It is on when a blank InprocServer32 key exists.
    private static TweakDef ClassicMenu() => new TweakDef
    {
        Name = "Classic right-click menu",
        Description = "Restore the full right-click menu on Windows 11",
        Category = "Files",
        IsOn = () =>
        {
            using var key = Registry.CurrentUser.OpenSubKey(ClassicMenuKey + @"\InprocServer32");
            return key != null;
        },
        Set = turnOn =>
        {
            if (turnOn)
            {
                using var key = Registry.CurrentUser.CreateSubKey(ClassicMenuKey + @"\InprocServer32");
                key.SetValue("", "");
            }
            else
            {
                Registry.CurrentUser.DeleteSubKeyTree(ClassicMenuKey, false);
            }
        },
    };

    // Hibernation writes a large file to disk. Turning it off frees that space.
    private static TweakDef Hibernation() => new TweakDef
    {
        Name = "Turn off hibernation",
        Description = "Deletes the hibernation file and frees disk space (skip this if you use hibernate)",
        Category = "Performance",
        IsOn = () => ReadDword(Registry.LocalMachine, PowerKey, "HibernateEnabled") == 0,
        Set = turnOn =>
        {
            int exitCode = Win.Run("powercfg", turnOn ? "/hibernate off" : "/hibernate on");
            if (exitCode != 0)
                throw new InvalidOperationException($"powercfg exited with code {exitCode}.");
        },
    };
}
