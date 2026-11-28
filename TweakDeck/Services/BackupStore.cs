using System.IO;
using System.Text.Json;

namespace TweakDeck.Services;

// Remembers the on/off state each tweak had before TweakDeck first changed it.
// The file lives in %APPDATA%\TweakDeck and is deleted once everything is undone.
public static class BackupStore
{
    private static readonly string Folder = System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TweakDeck");

    private static readonly string FilePath = System.IO.Path.Combine(Folder, "tweak-backup.json");

    public static Dictionary<string, bool> Load()
    {
        try
        {
            if (!File.Exists(FilePath)) return new Dictionary<string, bool>();
            return JsonSerializer.Deserialize<Dictionary<string, bool>>(File.ReadAllText(FilePath))
                   ?? new Dictionary<string, bool>();
        }
        catch (Exception)
        {
            return new Dictionary<string, bool>();
        }
    }

    public static void Save(Dictionary<string, bool> data)
    {
        Directory.CreateDirectory(Folder);

        if (data.Count == 0)
        {
            if (File.Exists(FilePath)) File.Delete(FilePath);
            return;
        }

        File.WriteAllText(FilePath, JsonSerializer.Serialize(data));
    }
}
