namespace TweakDeck.Services;

// Built-in Windows apps that most people don't use. Removed apps can be reinstalled from the Store.
public static class Debloat
{
    public static readonly (string Package, string Title)[] Known =
    {
        ("Microsoft.BingNews", "News"),
        ("Microsoft.BingWeather", "Weather"),
        ("Microsoft.GetHelp", "Get Help"),
        ("Microsoft.Getstarted", "Tips"),
        ("Microsoft.MicrosoftSolitaireCollection", "Solitaire"),
        ("Microsoft.WindowsFeedbackHub", "Feedback Hub"),
        ("Microsoft.ZuneVideo", "Movies & TV"),
        ("Microsoft.ZuneMusic", "Media Player"),
        ("Microsoft.YourPhone", "Phone Link"),
        ("Microsoft.MicrosoftOfficeHub", "Office promotion app"),
        ("Microsoft.Clipchamp", "Clipchamp"),
        ("Microsoft.People", "People"),
    };

    // Returns only the apps from the list that are actually installed on this PC.
    public static List<(string Package, string Title)> FindInstalled()
    {
        string output = Win.Capture("powershell",
            "-NoProfile -NonInteractive -Command \"$ErrorActionPreference = 'Stop'; Get-AppxPackage -AllUsers | ForEach-Object { $_.Name }\"");

        var installed = new HashSet<string>(
            output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
            StringComparer.OrdinalIgnoreCase);

        return Known.Where(k => installed.Contains(k.Package)).ToList();
    }

    public static void Remove(string package)
    {
        Win.Capture("powershell",
            $"-NoProfile -NonInteractive -Command \"$ErrorActionPreference = 'Stop'; Get-AppxPackage -AllUsers -Name '{package}' | Remove-AppxPackage -AllUsers\"");
    }
}
