using System.ComponentModel;
using System.Runtime.CompilerServices;
using TweakDeck.Data;
using TweakDeck.Services;

namespace TweakDeck.Models;

// One row in a list. Every page uses this, so the checkbox layout is the same everywhere.
public abstract class SelectableItem : INotifyPropertyChanged
{
    private bool _isSelected;

    public string Title { get; protected set; } = "";
    public string Description { get; protected set; } = "";
    public string Badge { get; protected set; } = "";

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected == value) return;
            _isSelected = value;
            OnPropertyChanged();
        }
    }

    public event PropertyChangedEventHandler PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string name = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}

public sealed class TweakItem : SelectableItem
{
    public TweakDef Def { get; }

    public TweakItem(TweakDef def)
    {
        Def = def;
        Title = def.Name;
        Description = def.Description;
        Badge = def.Category;
        IsSelected = def.IsOn();   // start with the setting's current state
    }
}

public sealed class AppItem : SelectableItem
{
    public AppDef Def { get; }

    public AppItem(AppDef def)
    {
        Def = def;
        Title = def.Name;
        Description = $"winget: {def.Winget}    choco: {(def.Choco ?? "not listed")}";
        Badge = def.Category;
    }
}

public sealed class ProgramItem : SelectableItem
{
    public InstalledProgram Program { get; }

    public ProgramItem(InstalledProgram program)
    {
        Program = program;
        Title = program.DisplayName;
        Description = string.IsNullOrWhiteSpace(program.Publisher) ? "Unknown publisher" : program.Publisher;
        Badge = program.Version;
    }
}

public sealed class PackageItem : SelectableItem
{
    public string Package { get; }

    public PackageItem(string package, string title)
    {
        Package = package;
        Title = title;
        Description = package;
        Badge = "Windows app";
    }
}

public sealed class PresetItem : SelectableItem
{
    public Preset Def { get; }

    public PresetItem(Preset def)
    {
        Def = def;
        Title = def.Name;
        Description = def.Description;
        Badge = $"{def.TweakNames.Length} tweaks, {def.AppNames.Length} apps";
    }
}
