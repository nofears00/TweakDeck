using TweakDeck.Models;

namespace TweakDeck.Services;

// Applies and undoes tweaks, saving each original state the first time it changes.
public static class TweakEngine
{
    // Makes each tweak match its checkbox. Returns how many changed and how many failed.
    public static (int Changed, int Failed) Apply(IEnumerable<TweakItem> items)
    {
        var backup = BackupStore.Load();
        int changed = 0;
        int failed = 0;

        foreach (var item in items)
        {
            try
            {
                bool current = item.Def.IsOn();
                if (item.IsSelected == current) continue;

                if (!backup.ContainsKey(item.Def.Name))
                    backup[item.Def.Name] = current;

                item.Def.Set(item.IsSelected);
                changed++;
            }
            catch (Exception)
            {
                failed++;
            }
        }

        BackupStore.Save(backup);
        return (changed, failed);
    }

    // Puts every tweak we changed back to the state it had before. Returns how many were restored.
    public static int UndoAll(IEnumerable<TweakItem> items)
    {
        var backup = BackupStore.Load();
        int restored = 0;

        foreach (var item in items)
        {
            if (!backup.TryGetValue(item.Def.Name, out bool wasOn)) continue;

            try
            {
                item.Def.Set(wasOn);
                item.IsSelected = wasOn;
                backup.Remove(item.Def.Name);
                restored++;
            }
            catch (Exception)
            {
                // Leave it in the backup so it can be tried again later.
            }
        }

        BackupStore.Save(backup);
        return restored;
    }
}
