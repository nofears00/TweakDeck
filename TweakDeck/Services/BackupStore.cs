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

    // Hold this lock for the entire apply or restore operation.
    public static FileStream OpenLock()
    {
        Directory.CreateDirectory(Folder);
        return File.Open(Path.Combine(Folder, "tweak-backup.lock"),
            FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
    }

    public static Dictionary<string, JsonElement> Load()
    {
        if (!File.Exists(FilePath)) return new Dictionary<string, JsonElement>();
        return JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(File.ReadAllText(FilePath))
               ?? throw new InvalidDataException("The tweak backup is empty.");
    }

    public static void Save(Dictionary<string, JsonElement> data)
    {
        if (data.Count == 0)
        {
            File.Delete(FilePath);
            return;
        }

        string temporaryPath = FilePath + ".tmp";
        using (var stream = File.Create(temporaryPath))
        {
            JsonSerializer.Serialize(stream, data);
            stream.Flush(flushToDisk: true);
        }
        File.Move(temporaryPath, FilePath, overwrite: true);
    }
}
