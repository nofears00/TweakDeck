using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using TweakDeck.Data;
using TweakDeck.Models;
using TweakDeck.Services;

namespace TweakDeck;

public partial class MainWindow : Window
{
    // The list on screen. Each page fills it with its own kind of item.
    private readonly ObservableCollection<SelectableItem> _shown = new();

    // Kept between pages, so ticks on the Tweaks and Apps pages survive switching.
    private readonly List<PresetItem> _presets;
    private readonly List<TweakItem> _tweaks;
    private readonly List<AppItem> _apps;

    private string _page = "presets";

    public MainWindow()
    {
        InitializeComponent();
        ItemList.ItemsSource = _shown;

        _presets = Presets.All.Select(p => new PresetItem(p)).ToList();
        _tweaks = Tweaks.All.Select(t => new TweakItem(t)).ToList();
        _apps = AppCatalog.All.Select(a => new AppItem(a)).ToList();

        ShowPage("presets");
    }

    /* ---------- Navigation ---------- */

    private void Nav_Click(object sender, RoutedEventArgs e)
    {
        ShowPage((string)((Button)sender).Tag);
    }

    private void ShowPage(string page)
    {
        _page = page;

        foreach (var (button, key) in new[]
        {
            (NavPresets, "presets"), (NavTweaks, "tweaks"), (NavApps, "apps"),
            (NavUninstall, "uninstall"), (NavDebloat, "debloat"),
        })
        {
            button.Style = (Style)FindResource(key == page ? "NavActive" : "NavButton");
        }

        SourcePanel.Visibility = page == "apps" ? Visibility.Visible : Visibility.Collapsed;
        ExtraButton.Visibility = page == "tweaks" ? Visibility.Visible : Visibility.Collapsed;
        SecondaryButton.Visibility = page == "tweaks" || page == "uninstall"
            ? Visibility.Visible : Visibility.Collapsed;
        SecondaryButton.Content = page == "uninstall" ? "Refresh list" : "Undo all";

        StatusText.Text = "";

        switch (page)
        {
            case "presets":
                SetPage("Presets",
                        "Pick a starting point for a fresh Windows install. Loading a preset ticks its tweaks and apps so you can review them.",
                        "Load selected presets");
                Fill(_presets);
                break;

            case "tweaks":
                SetPage("Tweaks",
                        "Ticked means on. Apply writes the changes. Some tweaks need Explorer restarted to show.",
                        "Apply tweaks");
                Fill(_tweaks);
                break;

            case "apps":
                SetPage("Install apps",
                        "Tick the apps you want, then install them with winget or Chocolatey. Each install runs in its own window.",
                        "Install selected");
                Fill(_apps);
                break;

            case "uninstall":
                SetPage("Uninstall apps",
                        "Programs installed on this PC. Each ticked program opens its own uninstaller, one after another.",
                        "Uninstall selected");
                Fill(Uninstaller.ListInstalled().Select(p => (SelectableItem)new ProgramItem(p)));
                break;

            case "debloat":
                SetPage("Remove Windows bloat",
                        "Built-in Windows apps most people don't use. You can reinstall any of them from the Microsoft Store.",
                        "Remove selected");
                Fill(Debloat.FindInstalled().Select(d => (SelectableItem)new PackageItem(d.Package, d.Title)));
                break;
        }
    }

    private void SetPage(string title, string subtitle, string actionText)
    {
        PageTitle.Text = title;
        PageSubtitle.Text = subtitle;
        ActionButton.Content = actionText;
    }

    private void Fill(IEnumerable<SelectableItem> items)
    {
        _shown.Clear();
        foreach (var item in items)
        {
            item.PropertyChanged -= Item_Changed;
            item.PropertyChanged += Item_Changed;
            _shown.Add(item);
        }
        UpdateCount();
    }

    // Keeps the "X of Y selected" label up to date as boxes are ticked.
    private void Item_Changed(object sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SelectableItem.IsSelected)) UpdateCount();
    }

    private void UpdateCount()
    {
        int selected = _shown.Count(i => i.IsSelected);
        CountText.Text = $"{selected} of {_shown.Count} selected";
    }

    /* ---------- Buttons ---------- */

    private async void Action_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            switch (_page)
            {
                case "presets": LoadPresets(); break;
                case "tweaks": ApplyTweaks(); break;
                case "apps": InstallApps(); break;
                case "uninstall": await UninstallSelected(); break;
                case "debloat": await RemoveSelectedBloat(); break;
            }
        }
        catch (Exception ex)
        {
            SetBusy(false);
            StatusText.Text = "Something went wrong: " + ex.Message;
        }
    }

    private void Secondary_Click(object sender, RoutedEventArgs e)
    {
        if (_page == "tweaks") UndoTweaks();
        else if (_page == "uninstall") ShowPage("uninstall");
    }

    private void Extra_Click(object sender, RoutedEventArgs e)
    {
        Win.RestartExplorer();
        StatusText.Text = "Explorer restarted.";
    }

    private void SelectAll_Click(object sender, RoutedEventArgs e)
    {
        foreach (var item in _shown) item.IsSelected = true;
    }

    private void Clear_Click(object sender, RoutedEventArgs e)
    {
        foreach (var item in _shown) item.IsSelected = false;
    }

    /* ---------- Actions ---------- */

    private void LoadPresets()
    {
        var chosen = _presets.Where(p => p.IsSelected).Select(p => p.Def).ToList();
        if (chosen.Count == 0)
        {
            StatusText.Text = "Tick at least one preset first.";
            return;
        }

        foreach (var preset in chosen)
        {
            foreach (var tweak in _tweaks)
                if (preset.TweakNames.Contains(tweak.Title)) tweak.IsSelected = true;

            foreach (var app in _apps)
                if (preset.AppNames.Contains(app.Title)) app.IsSelected = true;
        }

        foreach (var preset in _presets) preset.IsSelected = false;

        ShowPage("tweaks");
        StatusText.Text = $"Loaded {chosen.Count} preset(s). Check the boxes, then click Apply tweaks. Apps are on the Install page.";
    }

    private void ApplyTweaks()
    {
        var (changed, failed) = TweakEngine.Apply(_tweaks);

        if (failed > 0)
            StatusText.Text = $"{changed} change(s) made, {failed} failed. Make sure TweakDeck is running as administrator.";
        else if (changed == 0)
            StatusText.Text = "Nothing to change. The settings already match the boxes.";
        else
            StatusText.Text = $"{changed} change(s) applied. Click Restart Explorer to see them.";
    }

    private void UndoTweaks()
    {
        int restored = TweakEngine.UndoAll(_tweaks);
        StatusText.Text = restored == 0
            ? "Nothing to undo."
            : $"Restored {restored} setting(s). Click Restart Explorer to see them.";
    }

    private void InstallApps()
    {
        var picked = _apps.Where(a => a.IsSelected).Select(a => a.Def).ToList();
        if (picked.Count == 0)
        {
            StatusText.Text = "Tick at least one app first.";
            return;
        }

        bool useChocolatey = RadioChoco.IsChecked == true;
        string script = Installer.WriteScript(picked, useChocolatey);
        Installer.Open(script);
        StatusText.Text = "The install window is open. Follow its prompts.";
    }

    private async Task UninstallSelected()
    {
        var picked = _shown.OfType<ProgramItem>().Where(p => p.IsSelected).Select(p => p.Program).ToList();
        if (picked.Count == 0)
        {
            StatusText.Text = "Tick at least one program first.";
            return;
        }

        var answer = MessageBox.Show(this,
            $"Uninstall {picked.Count} program(s)? Each one opens its own uninstaller.",
            "TweakDeck", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (answer != MessageBoxResult.Yes) return;

        SetBusy(true);
        foreach (var program in picked)
        {
            StatusText.Text = $"Uninstalling {program.DisplayName}...";
            await Task.Run(() => Uninstaller.Run(program));
        }
        SetBusy(false);
        ShowPage("uninstall");
    }

    private async Task RemoveSelectedBloat()
    {
        var picked = _shown.OfType<PackageItem>().Where(p => p.IsSelected).ToList();
        if (picked.Count == 0)
        {
            StatusText.Text = "Tick at least one app first.";
            return;
        }

        var answer = MessageBox.Show(this,
            $"Remove {picked.Count} Windows app(s)? You can reinstall them from the Microsoft Store.",
            "TweakDeck", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (answer != MessageBoxResult.Yes) return;

        SetBusy(true);
        await Task.Run(() =>
        {
            foreach (var item in picked) Debloat.Remove(item.Package);
        });
        SetBusy(false);
        ShowPage("debloat");
        StatusText.Text = "Done. Anything you removed can be reinstalled from the Microsoft Store.";
    }

    private void SetBusy(bool busy)
    {
        ActionButton.IsEnabled = !busy;
        SecondaryButton.IsEnabled = !busy;
        Cursor = busy ? Cursors.Wait : null;
    }
}
