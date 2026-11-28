using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using TweakDeck.Data;
using TweakDeck.Models;
using TweakDeck.Services;

namespace TweakDeck;

public partial class MainWindow : Window
{
    // The list on screen. Each page fills it with its own kind of item.
    private List<SelectableItem> _shown = new();

    private readonly List<TweakItem> _tweaks;
    private readonly List<AppItem> _apps;
    private ListCollectionView _view;

    private string _page = "tweaks";
    private bool _busy;

    public MainWindow()
    {
        InitializeComponent();
        _tweaks = Tweaks.All.Select(t => new TweakItem(t)).ToList();
        _apps = AppCatalog.All.Select(a => new AppItem(a)).ToList();

        ShowPage("tweaks");
    }

    /* ---------- Navigation ---------- */

    private async void Nav_Click(object sender, RoutedEventArgs e)
    {
        string page = (string)((Button)sender).Tag;
        if (_page == page || _busy) return;

        ShowPage(page);
        if (page is "uninstall" or "debloat") await RefreshCleanupListAsync();
    }

    private void ShowPage(string page)
    {
        _page = page;
        SearchBox.Clear();
        ResultsScroll.ScrollToTop();

        foreach (var (button, key) in new[]
        {
            (NavTweaks, "tweaks"), (NavApps, "apps"),
            (NavUninstall, "uninstall"), (NavDebloat, "debloat"),
        })
        {
            button.Style = (Style)FindResource(key == page ? "NavActive" : "NavButton");
        }

        SourcePanel.Visibility = page == "apps" ? Visibility.Visible : Visibility.Collapsed;
        ExtraButton.Visibility = page == "tweaks" ? Visibility.Visible : Visibility.Collapsed;
        SecondaryButton.Visibility = page is "tweaks" or "uninstall" or "debloat"
            ? Visibility.Visible : Visibility.Collapsed;
        SecondaryButton.Content = page == "tweaks" ? "Undo all" : "Refresh list";
        SelectVisibleButton.Visibility = page == "tweaks" ? Visibility.Collapsed : Visibility.Visible;
        ClearButton.Content = page == "tweaks" ? "Discard edits" : "Clear visible";

        StatusText.Text = "";
        StatusText.ToolTip = null;

        switch (page)
        {

            case "tweaks":
                SetPage("Tweaks",
                        "Choose which Windows settings to turn on or off. Review the changes before applying.",
                        "Apply tweaks");
                Fill(_tweaks);
                break;

            case "apps":
                SetPage("Install apps",
                        "Queue your apps and follow the results in the install window.",
                        "Install selected");
                Fill(_apps);
                break;

            case "uninstall":
                SetPage("Uninstall apps",
                        "Programs installed on this PC. Each ticked program opens its own uninstaller, one after another.",
                        "Uninstall selected");
                Fill(Array.Empty<SelectableItem>());
                break;

            case "debloat":
                SetPage("Windows apps",
                        "Remove selected built-in apps for all users on this PC.",
                        "Remove selected");
                Fill(Array.Empty<SelectableItem>());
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
        foreach (var item in _shown) item.PropertyChanged -= Item_Changed;
        _shown = items.ToList();
        foreach (var item in _shown) item.PropertyChanged += Item_Changed;

        _view = new ListCollectionView(_shown) { Filter = MatchesSearch };
        ItemList.ItemsSource = _view;
        UpdateCount();
    }

    private bool MatchesSearch(object value)
    {
        var item = (SelectableItem)value;
        return SearchBox.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries).All(word =>
            item.Title.Contains(word, StringComparison.OrdinalIgnoreCase) ||
            item.Description.Contains(word, StringComparison.OrdinalIgnoreCase) ||
            item.Badge.Contains(word, StringComparison.OrdinalIgnoreCase));
    }

    private void Search_Changed(object sender, TextChangedEventArgs e)
    {
        if (_view == null) return;
        _view.Refresh();
        ResultsScroll.ScrollToTop();
        UpdateCount();
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control)
        {
            SearchBox.Focus();
            SearchBox.SelectAll();
            e.Handled = true;
        }
        else if (e.Key == Key.Escape && SearchBox.IsKeyboardFocusWithin)
        {
            SearchBox.Clear();
            e.Handled = true;
        }
    }

    private void Item_Changed(object sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(SelectableItem.IsSelected) or nameof(TweakItem.IsCurrentOn))
            UpdateCount();
    }

    private void UpdateCount()
    {
        int visible = _view.Count;
        int queued = _page == "tweaks"
            ? _tweaks.Count(item => item.IsPending)
            : _shown.Count(item => item.IsSelected);
        int visibleSelected = _page == "tweaks" ? 0 : _view.Cast<SelectableItem>().Count(item => item.IsSelected);
        CountText.Text = visible == _shown.Count ? $"{visible} items" : $"{visible} of {_shown.Count} items";
        QueueText.Text = _page == "tweaks" ? $"{queued} pending" : $"{queued} selected";
        EmptyText.Visibility = visible == 0 ? Visibility.Visible : Visibility.Collapsed;
        EmptyText.Text = _busy ? "Working…"
            : _shown.Count == 0 ? "No items to show." : "No results. Try a different search.";
        ActionButton.IsEnabled = !_busy && queued > 0;
        ClearButton.IsEnabled = !_busy && (_page == "tweaks" ? queued : visibleSelected) > 0;
        SelectVisibleButton.IsEnabled = !_busy && visible > visibleSelected;
    }

    /* ---------- Buttons ---------- */

    private async void Action_Click(object sender, RoutedEventArgs e)
    {
        if (_busy) return;
        StatusText.ToolTip = null;
        try
        {
            switch (_page)
            {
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

    private async void Secondary_Click(object sender, RoutedEventArgs e)
    {
        if (_busy) return;
        try
        {
            if (_page == "tweaks") UndoTweaks();
            else await RefreshCleanupListAsync();
        }
        catch (Exception ex)
        {
            StatusText.Text = "Could not finish: " + ex.Message;
        }
    }

    private void Extra_Click(object sender, RoutedEventArgs e)
    {
        Win.RestartExplorer();
        StatusText.Text = "Explorer restarted.";
    }

    private void SelectAll_Click(object sender, RoutedEventArgs e)
    {
        foreach (SelectableItem item in _view) item.IsSelected = true;
    }

    private void Clear_Click(object sender, RoutedEventArgs e)
    {
        if (_page == "tweaks")
        {
            foreach (var item in _tweaks) item.IsSelected = item.IsCurrentOn;
        }
        else
        {
            foreach (SelectableItem item in _view) item.IsSelected = false;
        }
    }

    /* ---------- Actions ---------- */


    private void ApplyTweaks()
    {
        var pending = _tweaks.Where(item => item.IsPending).ToArray();
        if (pending.Length == 0) return;

        string changes = string.Join(Environment.NewLine,
            pending.Select(item => $"{(item.IsSelected ? "On" : "Off")}   {item.Title}"));
        var answer = MessageBox.Show(this, changes, "Review Windows changes",
            MessageBoxButton.OKCancel, MessageBoxImage.Question, MessageBoxResult.Cancel);
        if (answer != MessageBoxResult.OK) return;

        var (changed, failed) = TweakEngine.Apply(pending);

        if (failed > 0)
            StatusText.Text = $"{changed} change(s) made, {failed} failed. Make sure TweakDeck is running as administrator.";
        else if (changed == 0)
            StatusText.Text = "Nothing to change. The settings already match the boxes.";
        else
            StatusText.Text = $"{changed} change(s) applied. Click Restart Explorer to see them.";
    }

    private void UndoTweaks()
    {
        var (restored, failed) = TweakEngine.UndoAll(_tweaks);
        StatusText.Text = failed > 0
            ? $"Restored {restored} setting(s). {failed} could not be restored and can be retried."
            : restored == 0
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
        var picked = _shown.OfType<ProgramItem>().Where(p => p.IsSelected).ToList();
        if (picked.Count == 0)
        {
            StatusText.Text = "Tick at least one program first.";
            return;
        }

        var answer = MessageBox.Show(this,
            $"Uninstall {picked.Count} program(s)? Each one opens its own uninstaller.",
            "TweakDeck", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No);
        if (answer != MessageBoxResult.Yes) return;

        await RunCleanupAsync(picked, "Uninstalling", item => Uninstaller.Run(item.Program));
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
            $"Remove {picked.Count} Windows app(s) for all users on this PC?",
            "TweakDeck", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No);
        if (answer != MessageBoxResult.Yes) return;

        await RunCleanupAsync(picked, "Removing", item => Debloat.Remove(item.Package));
    }

    private async Task RefreshCleanupListAsync()
    {
        SetBusy(true);
        StatusText.ToolTip = null;
        StatusText.Text = "Checking installed apps…";
        try
        {
            await LoadCleanupItemsAsync();
            StatusText.Text = "";
        }
        catch (Exception ex)
        {
            StatusText.Text = "Could not read installed apps.";
            StatusText.ToolTip = ex.Message;
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async Task LoadCleanupItemsAsync()
    {
        var items = _page == "uninstall"
            ? await Task.Run(() => Uninstaller.ListInstalled().Select(app => (SelectableItem)new ProgramItem(app)).ToList())
            : await Task.Run(() => Debloat.FindInstalled().Select(app => (SelectableItem)new PackageItem(app.Package, app.Title)).ToList());
        Fill(items);
    }

    private async Task RunCleanupAsync<T>(IReadOnlyList<T> items, string activity, Action<T> run)
        where T : SelectableItem
    {
        var failures = new List<string>();
        int completed = 0;
        SetBusy(true);
        try
        {
            foreach (var item in items)
            {
                StatusText.Text = $"{activity} {item.Title} ({completed + failures.Count + 1} of {items.Count})…";
                try
                {
                    await Task.Run(() => run(item));
                    item.IsSelected = false;
                    completed++;
                }
                catch (Exception ex)
                {
                    failures.Add($"{item.Title}: {ex.Message}");
                }
            }

            string summary = $"{completed} completed · {failures.Count} failed";
            if (failures.Count > 0) summary += ". Hover here for details.";
            StatusText.Text = summary;
            try
            {
                await LoadCleanupItemsAsync();
            }
            catch (Exception ex)
            {
                StatusText.Text = summary + " Could not refresh the list.";
                failures.Add(ex.Message);
            }
            StatusText.ToolTip = failures.Count > 0 ? string.Join(Environment.NewLine, failures) : null;
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void SetBusy(bool busy)
    {
        _busy = busy;
        Sidebar.IsEnabled = !busy;
        ItemList.IsEnabled = !busy;
        SearchBox.IsEnabled = !busy;
        SecondaryButton.IsEnabled = !busy;
        UpdateCount();
        Cursor = busy ? Cursors.Wait : null;
    }
}
