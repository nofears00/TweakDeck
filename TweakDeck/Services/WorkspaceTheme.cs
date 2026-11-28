using System.Windows;
using Microsoft.Win32;

namespace TweakDeck.Services;

internal enum ThemeMode { System, Light, Dark }

internal static class WorkspaceTheme
{
    private const string Preferences = @"Software\TweakDeck\Preferences";
    private const string Personalize = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
    private static ResourceDictionary _palette;
    internal static bool IsDark { get; private set; }

    internal static ThemeMode ReadPreference()
    {
        using var key = Registry.CurrentUser.OpenSubKey(Preferences);
        return Enum.TryParse<ThemeMode>(key?.GetValue("Theme") as string, out var mode) && Enum.IsDefined(mode)
            ? mode : ThemeMode.System;
    }

    internal static void SavePreference(ThemeMode mode)
    {
        using var key = Registry.CurrentUser.CreateSubKey(Preferences);
        key.SetValue("Theme", mode.ToString());
    }

    internal static void Apply(ThemeMode mode)
    {
        using var system = mode == ThemeMode.System ? Registry.CurrentUser.OpenSubKey(Personalize) : null;
        bool dark = mode == ThemeMode.Dark || (mode == ThemeMode.System && system?.GetValue("AppsUseLightTheme") is 0);
        var dictionaries = Application.Current.Resources.MergedDictionaries;
        if (_palette != null && dictionaries.Contains(_palette) && dark == IsDark) return;

        var palette = new ResourceDictionary
        {
            Source = new Uri($"/TweakDeck;component/Themes/{(dark ? "Dark" : "Light")}.xaml", UriKind.Relative),
        };
        if (_palette != null) dictionaries.Remove(_palette);
        dictionaries.Add(palette);
        _palette = palette;
        IsDark = dark;
    }
}
