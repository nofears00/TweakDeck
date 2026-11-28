using System.Text.Json;
using TweakDeck.Models;

namespace TweakDeck.Services;

// Applies and undoes tweaks, saving each original state the first time it changes.
public static class TweakEngine
{
    // Makes each tweak match its checkbox. Returns how many changed and how many failed.
    public static (int Changed, int Failed) Apply(IEnumerable<TweakItem> items)
    {
        using var backupLock = BackupStore.OpenLock();
        var backup = BackupStore.Load();
        int changed = 0;
        int failed = 0;

        foreach (var item in items)
        {
            try
            {
                bool current = item.Def.IsOn();
                if (item.IsSelected == current)
                {
                    item.RefreshState();
                    continue;
                }

                if (!backup.ContainsKey(item.Def.Name))
                {
                    backup[item.Def.Name] = item.Def.CaptureOriginal?.Invoke()
                        ?? JsonSerializer.SerializeToElement(current);
                    try
                    {
                        BackupStore.Save(backup);
                    }
                    catch
                    {
                        backup.Remove(item.Def.Name);
                        throw;
                    }
                }

                item.Def.Set(item.IsSelected);
                item.RefreshState();
                if (item.IsPending)
                {
                    failed++;
                    continue;
                }
                changed++;
            }
            catch (Exception)
            {
                failed++;
            }
        }

        return (changed, failed);
    }

    // Puts every tweak we changed back to the state it had before. Returns how many were restored.
    public static (int Restored, int Failed) UndoAll(IEnumerable<TweakItem> items)
    {
        using var backupLock = BackupStore.OpenLock();
        var backup = BackupStore.Load();
        int restored = 0;
        int failed = 0;

        foreach (var item in items)
        {
            if (!backup.TryGetValue(item.Def.Name, out var original)) continue;

            try
            {
                // Existing backups and on/off-only tweaks store a boolean.
                if (original.ValueKind is JsonValueKind.True or JsonValueKind.False)
                    item.Def.Set(original.GetBoolean());
                else
                    item.Def.RestoreOriginal(original);

                item.RefreshState(resetSelection: true);
            }
            catch (Exception)
            {
                // Leave it in the backup so it can be tried again later.
                failed++;
                continue;
            }

            backup.Remove(item.Def.Name);
            BackupStore.Save(backup);
            restored++;
        }

        return (restored, failed);
    }
}
