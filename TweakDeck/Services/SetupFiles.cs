using System.IO;
using System.Text.Json;

namespace TweakDeck.Services;

internal sealed record SetupFile(int Format, Dictionary<string, bool> Tweaks, string[] Apps);

internal static class SetupFiles
{
    private const int MaxBytes = 128 * 1024;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    internal static SetupFile Read(string path)
    {
        using var stream = File.OpenRead(path);
        return Read(stream);
    }

    internal static SetupFile ReadPreset(string name)
    {
        using var stream = typeof(SetupFiles).Assembly.GetManifestResourceStream($"TweakDeck.Configs.{name}.tweakdeck.json")
            ?? throw new InvalidDataException("This preset is missing from the app.");
        return Read(stream);
    }

    private static SetupFile Read(Stream stream)
    {
        if (stream.Length == 0 || stream.Length > MaxBytes)
            throw new InvalidDataException("The setup file must be between 1 byte and 128 KB.");
        var file = JsonSerializer.Deserialize<SetupFile>(stream, Json);
        if (file?.Format != 1 || file.Apps == null || file.Tweaks == null || file.Apps.Any(string.IsNullOrWhiteSpace))
            throw new InvalidDataException("This is not a supported TweakDeck setup file.");
        return file;
    }

    internal static void Write(string path, Dictionary<string, bool> tweaks, string[] apps)
    {
        File.WriteAllText(path, JsonSerializer.Serialize(new SetupFile(1, tweaks, apps), Json));
    }
}
