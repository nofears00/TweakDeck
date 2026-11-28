using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Microsoft.Win32;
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

    private static readonly string[] Pages = ["general", "tweaks", "apps", "uninstall", "debloat", "configs"];
    private static readonly HashSet<string> RecommendedTweaks =
    [
        "Show file extensions", "Open Explorer to This PC", "Hide cloud storage tips", "Confirm file deletion",
        "Hide Task View button", "Enable taskbar End task", "Turn off title bar shake",
    ];
    private string _page = "general";
    private bool _busy;
    private bool _playedEntrance;
    private bool _checkedOnStartup;
    private bool _reviewOpen;
    private int _reviewTransition;
    private ThemeMode _themeMode;
    private bool _themeReady;
    private bool IsTweakPage => _page is "general" or "tweaks";

    public MainWindow(bool skipStartupUpdate = false)
    {
        _themeMode = WorkspaceTheme.ReadPreference();
        WorkspaceTheme.Apply(_themeMode);
        InitializeComponent();
        ThemePicker.SelectedIndex = (int)_themeMode;
        _themeReady = true;
        SystemEvents.UserPreferenceChanged += SystemPreferenceChanged;
        Closed += (_, _) => SystemEvents.UserPreferenceChanged -= SystemPreferenceChanged;
        VersionLabel.Text = $"v{typeof(MainWindow).Assembly.GetName().Version.ToString(3)}";
        _checkedOnStartup = skipStartupUpdate;
        _tweaks = Tweaks.All.Where(t => Environment.OSVersion.Version.Build >= t.MinimumWindowsBuild)
            .Select(t => new TweakItem(t)).ToList();
        _apps = AppCatalog.All.OrderBy(a => a.Category).ThenBy(a => a.Name).Select(a => new AppItem(a)).ToList();
        ShowPage("general");
    }

    [DllImport("dwmapi.dll", ExactSpelling = true)]
    private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

    private void Window_SourceInitialized(object sender, EventArgs e) => UpdateTitleBarTheme();

    private void UpdateTitleBarTheme()
    {
        if (SystemParameters.HighContrast) return;
        const int immersiveDarkMode = 20;
        const int legacyImmersiveDarkMode = 19;
        int enabled = WorkspaceTheme.IsDark ? 1 : 0;
        IntPtr handle = new WindowInteropHelper(this).Handle;
        if (handle == IntPtr.Zero) return;
        if (DwmSetWindowAttribute(handle, immersiveDarkMode, ref enabled, sizeof(int)) != 0)
            DwmSetWindowAttribute(handle, legacyImmersiveDarkMode, ref enabled, sizeof(int));
    }

    private void SystemPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
    {
        if (Dispatcher.HasShutdownStarted) return;
        Dispatcher.BeginInvoke(() =>
        {
            if (_themeMode != ThemeMode.System || !IsLoaded) return;
            WorkspaceTheme.Apply(_themeMode);
            UpdateTitleBarTheme();
        });
    }

    private void ThemePicker_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (!_themeReady || ThemePicker.SelectedIndex < 0) return;
        var selected = (ThemeMode)ThemePicker.SelectedIndex;
        WorkspaceTheme.SavePreference(selected);
        _themeMode = selected;
        WorkspaceTheme.Apply(selected);
        UpdateTitleBarTheme();
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        if (_playedEntrance || !SystemParameters.ClientAreaAnimation) return;

        _playedEntrance = true;
        var offset = new TranslateTransform();
        PageHeader.RenderTransform = offset;
        offset.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(6, 0, TimeSpan.FromMilliseconds(200))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
            FillBehavior = FillBehavior.Stop,
        });
    }

    private async void Window_ContentRendered(object sender, EventArgs e)
    {
        if (_checkedOnStartup) return;
        _checkedOnStartup = true;
        await CheckUpdatesAsync(manual: false);
    }

    private async void CheckUpdates_Click(object sender, RoutedEventArgs e) =>
        await CheckUpdatesAsync(manual: true);

    private async Task CheckUpdatesAsync(bool manual)
    {
        if (!UpdateButton.IsEnabled || _busy) return;
        UpdateButton.IsEnabled = false;
        bool downloading = false;
        try
        {
            if (manual) StatusText.Text = "Checking for updates…";
            var release = await Updates.CheckAsync();
            if (_busy || !IsLoaded) return;
            if (release == null)
            {
                if (manual) StatusText.Text = "TweakDeck is up to date.";
                return;
            }

            string prompt = $"Update to TweakDeck {release.Name}? TweakDeck will restart after applying the update. Pending selections will be cleared.";
            var answer = MessageBox.Show(this, prompt, "TweakDeck update",
                MessageBoxButton.YesNo, MessageBoxImage.Information, MessageBoxResult.No);
            if (answer != MessageBoxResult.Yes)
            {
                if (manual) StatusText.Text = $"TweakDeck {release.Name} is available.";
                return;
            }

            downloading = true;
            SetBusy(true);
            StatusText.Text = "Downloading and verifying the update…";
            await Updates.DownloadAndStartAsync(release);
            Close();
        }
        catch (Exception ex)
        {
            if ((manual || downloading) && IsLoaded)
            {
                StatusText.Text = downloading ? "Could not start the verified update." : "Could not check for updates.";
                StatusText.ToolTip = ex.Message;
            }
        }
        finally
        {
            UpdateButton.IsEnabled = true;
            if (downloading) SetBusy(false);
        }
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
        SetReviewOpen(false, animate: false);
        int direction = Array.IndexOf(Pages, page) >= Array.IndexOf(Pages, _page) ? 1 : -1;
        _page = page;
        QueuedOnly.IsChecked = false;
        SearchBox.Clear();
        ResultsScroll.ScrollToTop();

        foreach (var (button, key) in new[]
        {
            (NavGeneral, "general"), (NavTweaks, "tweaks"), (NavApps, "apps"), (NavConfigs, "configs"),
            (NavUninstall, "uninstall"), (NavDebloat, "debloat"),
        })
        {
            button.Style = (Style)FindResource(key == page ? "NavActive" : "NavButton");
        }

        bool isTweaks = IsTweakPage;
        bool isConfigs = page == "configs";
        ConfigPage.Visibility = isConfigs ? Visibility.Visible : Visibility.Collapsed;
        QueuePage.Visibility = isConfigs ? Visibility.Collapsed : Visibility.Visible;
        QueueFooter.Visibility = QueuePage.Visibility;
        ConfigFooter.Visibility = ConfigPage.Visibility;
        CountText.Visibility = QueuePage.Visibility;
        EntryHeading.Text = page == "general" ? "Recommended setting" : isTweaks ? "Setting" : "App";
        CategoryHeading.Text = page == "uninstall" ? "Version" : "Category";
        SelectionHeading.Text = isTweaks ? "State" : "Select";
        SourcePanel.Visibility = page == "apps" ? Visibility.Visible : Visibility.Collapsed;
        ThemePanel.Visibility = page == "general" ? Visibility.Visible : Visibility.Collapsed;
        bool hasCategories = page is "tweaks" or "apps";
        CategoryFilters.Visibility = hasCategories ? Visibility.Visible : Visibility.Collapsed;
        if (hasCategories)
        {
            IEnumerable<SelectableItem> items = isTweaks ? _tweaks : _apps;
            CategoryFilters.ItemsSource = items.Select(item => item.Badge).Distinct().Prepend("All").ToArray();
            CategoryFilters.SelectedIndex = 0;
        }
        ExtraButton.Visibility = isTweaks ? Visibility.Visible : Visibility.Collapsed;
        SecondaryButton.Visibility = page is "general" or "tweaks" or "uninstall" or "debloat"
            ? Visibility.Visible : Visibility.Collapsed;
        SecondaryButton.Content = isTweaks ? "Undo tweaks" : "Refresh list";
        SelectVisibleButton.Visibility = isTweaks ? Visibility.Collapsed : Visibility.Visible;
        ClearVisibleButton.Visibility = SelectVisibleButton.Visibility;
        RestartNote.Visibility = ExtraButton.Visibility;
        ClearButton.Content = isTweaks ? "Discard edits" : "Clear queue";

        StatusText.Text = "";
        StatusText.ToolTip = null;

        switch (page)
        {
            case "general":
                SetPage("General", "A quick start for File Explorer, the taskbar, and window behavior.",
                        "Pending changes", "Apply tweaks");
                Fill(_tweaks);
                break;

            case "tweaks":
                SetPage("Windows tweaks", "Change Windows settings for File Explorer, the taskbar, and more.",
                        "Pending changes", "Apply tweaks");
                Fill(_tweaks);
                break;

            case "apps":
                SetPage("Install apps", "Pick apps to install in one batch.",
                        "Install queue", "Install selected");
                Fill(_apps);
                break;

            case "configs":
                SetPage("Configs", "Queue a preset, load a config file, or save your current queues.", "", "");
                Fill(Array.Empty<SelectableItem>());
                UpdateConfigSummary();
                break;

            case "uninstall":
                SetPage("Uninstall apps", "Run the uninstallers for programs on this PC.",
                        "Uninstall queue", "Uninstall selected");
                Fill(Array.Empty<SelectableItem>());
                break;

            case "debloat":
                SetPage("Windows apps", "Remove built-in Windows apps for all users on this PC.",
                        "Removal queue", "Remove selected");
                Fill(Array.Empty<SelectableItem>());
                break;
        }

        if (IsLoaded && SystemParameters.ClientAreaAnimation)
        {
            var offset = new TranslateTransform();
            WorkspaceContent.RenderTransform = offset;
            offset.BeginAnimation(TranslateTransform.XProperty, Ease(26 * direction, 0, 210));
            WorkspaceContent.BeginAnimation(OpacityProperty, Ease(.42, 1, 190));
        }
    }

    private void SetPage(string title, string subtitle, string reviewTitle, string actionText)
    {
        PageTitle.Text = title;
        PageSubtitle.Text = subtitle;
        ReviewTitle.Text = reviewTitle;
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
        if (_page == "general" && !RecommendedTweaks.Contains(item.Title)) return false;
        if (QueuedOnly.IsChecked == true && !IsQueued(item)) return false;
        if (_page is "tweaks" or "apps" && CategoryFilters.SelectedIndex > 0 &&
            !Equals(item.Badge, CategoryFilters.SelectedItem)) return false;

        return SearchBox.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries).All(word =>
            item.Title.Contains(word, StringComparison.OrdinalIgnoreCase) ||
            item.Description.Contains(word, StringComparison.OrdinalIgnoreCase) ||
            item.Badge.Contains(word, StringComparison.OrdinalIgnoreCase));
    }

    private void Search_Changed(object sender, TextChangedEventArgs e)
    {
        RefreshFilter();
    }

    private void Category_Changed(object sender, SelectionChangedEventArgs e)
    {
        RefreshFilter();
    }

    private void QueuedOnly_Changed(object sender, RoutedEventArgs e) => RefreshFilter();

    private static bool IsQueued(SelectableItem item) => item.IsToggle ? item.IsPending : item.IsSelected;

    private void RefreshFilter()
    {
        if (_view == null) return;
        _view.Refresh();
        ResultsScroll.ScrollToTop();
        UpdateCount();
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (_page != "configs" && e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control)
        {
            SetReviewOpen(false);
            SearchBox.Focus();
            SearchBox.SelectAll();
            e.Handled = true;
        }
        else if (e.Key == Key.Escape && ReviewOverlay.Visibility == Visibility.Visible)
        {
            SetReviewOpen(false);
            ReviewButton.Focus();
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
        {
            if (QueuedOnly.IsChecked == true) _view.Refresh();
            UpdateCount();
        }
    }

    private void UpdateCount()
    {
        int visible = _view.Count;
        bool isTweaks = IsTweakPage;
        var queue = _shown.Where(IsQueued).ToArray();
        int count = queue.Length;
        int visibleSelected = isTweaks ? 0 : _view.Cast<SelectableItem>().Count(item => item.IsSelected);
        int total = _page == "general" ? _shown.Count(item => RecommendedTweaks.Contains(item.Title)) : _shown.Count;
        CountText.Text = visible == total ? $"{visible} items" : $"{visible} of {total} items";
        QueueText.Text = isTweaks ? $"{count} pending" : $"{count} selected";
        ReviewButton.Content = count == 0 ? "Review" : $"Review ({count})";
        ReviewButton.IsEnabled = !_busy && count > 0;
        if (count == 0 && !_busy) SetReviewOpen(false);
        ReviewItems.ItemsSource = queue;
        QueueEmpty.Visibility = count == 0 ? Visibility.Visible : Visibility.Collapsed;
        QueueEmpty.Text = isTweaks ? "Toggle a setting to preview the change here." : "Select apps to review them here.";
        EmptyText.Visibility = visible == 0 ? Visibility.Visible : Visibility.Collapsed;
        EmptyText.Text = _busy ? "Working…"
            : _shown.Count == 0 ? "No items to show."
            : QueuedOnly.IsChecked == true ? "No queued items match this view." : "No matches. Try another search or filter.";
        ActionButton.IsEnabled = !_busy && count > 0;
        ClearButton.IsEnabled = !_busy && count > 0;
        ClearVisibleButton.IsEnabled = !_busy && visibleSelected > 0;
        SelectVisibleButton.IsEnabled = !_busy && visible > visibleSelected;
    }

    /* ---------- Buttons ---------- */

    private void Review_Click(object sender, RoutedEventArgs e)
    {
        if (!_busy) SetReviewOpen(true);
    }

    private void CloseReview_Click(object sender, RoutedEventArgs e)
    {
        SetReviewOpen(false);
        ReviewButton.Focus();
    }

    private void ReviewBackdrop_Click(object sender, MouseButtonEventArgs e) =>
        CloseReview_Click(sender, e);

    private static DoubleAnimation Ease(double from, double to, int milliseconds) =>
        new(from, to, TimeSpan.FromMilliseconds(milliseconds))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
        };

    private void SetReviewOpen(bool open, bool animate = true)
    {
        if (_reviewOpen == open && animate) return;
        _reviewOpen = open;
        int transition = ++_reviewTransition;
        QueuePage.IsEnabled = !open;
        QueueFooter.IsEnabled = !open;
        var offset = (TranslateTransform)ReviewDrawer.RenderTransform;
        if (!animate || !IsLoaded || !SystemParameters.ClientAreaAnimation)
        {
            offset.BeginAnimation(TranslateTransform.XProperty, null);
            ReviewScrim.BeginAnimation(OpacityProperty, null);
            ReviewOverlay.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
        }
        else if (open)
        {
            ReviewOverlay.Visibility = Visibility.Visible;
            offset.BeginAnimation(TranslateTransform.XProperty, Ease(48, 0, 190));
            ReviewScrim.BeginAnimation(OpacityProperty, Ease(0, 1, 170));
        }
        else
        {
            var close = Ease(offset.X, 45, 140);
            close.Completed += (_, _) =>
            {
                if (_reviewTransition == transition) ReviewOverlay.Visibility = Visibility.Collapsed;
            };
            offset.BeginAnimation(TranslateTransform.XProperty, close);
            ReviewScrim.BeginAnimation(OpacityProperty, Ease(ReviewScrim.Opacity, 0, 130));
        }
        if (open) CloseReviewButton.Focus();
    }

    private async void Action_Click(object sender, RoutedEventArgs e)
    {
        if (_busy) return;
        StatusText.ToolTip = null;
        try
        {
            switch (_page)
            {
                case "general":
                case "tweaks": await ApplyTweaks(); break;
                case "apps": await InstallApps(); break;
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
            if (IsTweakPage) UndoTweaks();
            else await RefreshCleanupListAsync();
        }
        catch (Exception ex)
        {
            StatusText.Text = "Could not finish: " + ex.Message;
        }
    }

    private async void Extra_Click(object sender, RoutedEventArgs e)
    {
        if (!_busy) await RestartExplorerAsync();
    }

    private void SelectAll_Click(object sender, RoutedEventArgs e)
    {
        foreach (var item in _view.Cast<SelectableItem>().ToArray()) item.IsSelected = true;
    }

    private void Clear_Click(object sender, RoutedEventArgs e)
    {
        foreach (var item in _view.Cast<SelectableItem>().ToArray()) item.IsSelected = false;
    }

    private void ClearQueue_Click(object sender, RoutedEventArgs e)
    {
        foreach (var item in _shown) RemoveFromQueue(item);
    }

    private const string SetupFileFilter = "TweakDeck setup (*.tweakdeck.json)|*.tweakdeck.json";

    private void SaveSetup_Click(object sender, RoutedEventArgs e)
    {
        if (_busy) return;
        StatusText.ToolTip = null;
        var tweaks = _tweaks.Where(item => item.IsPending).ToDictionary(item => item.Def.Name, item => item.IsSelected);
        var apps = _apps.Where(item => item.IsSelected).Select(item => item.Def.Winget).ToArray();
        if (tweaks.Count == 0 && apps.Length == 0)
        {
            StatusText.Text = "Queue a tweak or app before saving a setup.";
            return;
        }

        var dialog = new SaveFileDialog { Filter = SetupFileFilter, DefaultExt = ".tweakdeck.json", FileName = "My setup.tweakdeck.json" };
        if (dialog.ShowDialog(this) != true) return;
        try
        {
            SetupFiles.Write(dialog.FileName, tweaks, apps);
            StatusText.Text = $"Saved {tweaks.Count} tweak changes and {apps.Length} apps.";
        }
        catch (Exception ex)
        {
            StatusText.Text = "Could not save the setup file.";
            StatusText.ToolTip = ex.Message;
        }
    }

    private void LoadSetup_Click(object sender, RoutedEventArgs e)
    {
        if (_busy) return;
        var dialog = new OpenFileDialog { Filter = SetupFileFilter };
        if (dialog.ShowDialog(this) != true) return;
        QueueSetup(() => SetupFiles.Read(dialog.FileName));
    }

    private void QueuePreset_Click(object sender, RoutedEventArgs e)
    {
        if (_busy || ((Button)sender).Tag is not string name) return;
        QueueSetup(() => SetupFiles.ReadPreset(name));
    }

    private void QueueSetup(Func<SetupFile> load)
    {
        StatusText.ToolTip = null;
        try
        {
            var setup = load();
            var tweakNames = _tweaks.ToDictionary(item => item.Def.Name);
            var appIds = _apps.ToDictionary(item => item.Def.Winget, StringComparer.OrdinalIgnoreCase);
            int unavailable = 0, changes = 0, apps = 0;
            foreach (var (name, enabled) in setup.Tweaks)
            {
                if (!tweakNames.TryGetValue(name, out var tweak))
                {
                    unavailable++;
                    continue;
                }
                tweak.IsSelected = enabled;
                if (tweak.IsPending) changes++;
            }
            foreach (string id in setup.Apps.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (!appIds.TryGetValue(id, out var app))
                {
                    unavailable++;
                    continue;
                }
                app.IsSelected = true;
                apps++;
            }
            StatusText.Text = $"Loaded {changes} pending tweaks and {apps} selected apps."
                + (unavailable > 0 ? $" {unavailable} unavailable entries skipped." : "");
            UpdateConfigSummary();
        }
        catch (Exception ex)
        {
            StatusText.Text = "Could not load the config.";
            StatusText.ToolTip = ex.Message;
        }
    }

    private void UpdateConfigSummary()
    {
        ConfigQueueSummary.Text = $"{_tweaks.Count(item => item.IsPending)} pending tweaks · "
            + $"{_apps.Count(item => item.IsSelected)} selected apps";
    }

    private void RemoveQueued_Click(object sender, RoutedEventArgs e)
    {
        if (((Button)sender).DataContext is SelectableItem item) RemoveFromQueue(item);
    }

    private static void RemoveFromQueue(SelectableItem item)
    {
        item.IsSelected = item is TweakItem tweak && tweak.IsCurrentOn;
    }

    /* ---------- Actions ---------- */


    private async Task ApplyTweaks()
    {
        var pending = _tweaks.Where(item => item.IsPending).ToArray();
        if (pending.Length == 0) return;

        var (changed, failed) = TweakEngine.Apply(pending);
        string result = changed == 1 ? "1 change applied." : $"{changed} changes applied.";
        if (failed > 0) result += $" {failed} failed.";
        if (changed > 0)
            await RestartExplorerAsync(result);
        else
            StatusText.Text = failed > 0 ? result : "Windows already matches these settings.";
    }

    private async Task RestartExplorerAsync(string result = "")
    {
        string prefix = string.IsNullOrEmpty(result) ? "" : result + " ";
        SetBusy(true);
        StatusText.ToolTip = null;
        StatusText.Text = prefix + "Restarting Explorer…";
        try
        {
            await Task.Run(Win.RestartExplorer);
            StatusText.Text = prefix + "Explorer restarted.";
        }
        catch (Exception ex)
        {
            StatusText.Text = prefix + "Explorer restart failed. Try Restart Explorer again.";
            StatusText.ToolTip = ex.Message;
        }
        finally
        {
            SetBusy(false);
        }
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

    private async Task InstallApps()
    {
        var picked = _apps.Where(a => a.IsSelected).Select(a => a.Def).ToList();
        if (picked.Count == 0)
        {
            StatusText.Text = "Tick at least one app first.";
            return;
        }

        bool useChocolatey = RadioChoco.IsChecked == true;
        int installed = 0, skipped = 0;
        bool restartRequired = false;
        var failures = new List<string>();
        SetBusy(true);
        try
        {
            StatusText.Text = useChocolatey ? "Preparing Chocolatey…" : "Checking WinGet…";
            string manager = await Task.Run(() => Installer.Prepare(useChocolatey));
            for (int i = 0; i < picked.Count; i++)
            {
                var app = picked[i];
                if (useChocolatey && app.Choco == null)
                {
                    skipped++;
                    continue;
                }

                StatusText.Text = $"Installing {app.Name} ({i + 1} of {picked.Count})…";
                try
                {
                    int exitCode = await Task.Run(() => Installer.Install(manager, app, useChocolatey));
                    if (exitCode == 0 || (useChocolatey && exitCode is 1641 or 3010))
                    {
                        installed++;
                        restartRequired |= exitCode != 0;
                    }
                    else
                        failures.Add($"{app.Name}: exit code 0x{exitCode:X8}");
                }
                catch (Exception ex)
                {
                    failures.Add($"{app.Name}: {ex.Message}");
                }
            }

            StatusText.Text = $"{installed} completed, {failures.Count} failed, {skipped} skipped."
                + (restartRequired ? " Restart required." : "");
            if (failures.Count > 0)
                StatusText.ToolTip = string.Join(Environment.NewLine, failures);
        }
        catch (Exception ex)
        {
            StatusText.Text = "Could not start the install queue.";
            StatusText.ToolTip = ex.Message;
        }
        finally
        {
            SetBusy(false);
        }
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
        ConfigPage.IsEnabled = !busy;
        ItemList.IsEnabled = !busy;
        ReviewItems.IsEnabled = !busy;
        SearchBox.IsEnabled = !busy;
        CategoryFilters.IsEnabled = !busy;
        SourcePanel.IsEnabled = !busy;
        SecondaryButton.IsEnabled = !busy;
        ExtraButton.IsEnabled = !busy;
        UpdateCount();
        Cursor = busy ? Cursors.Wait : null;
    }
}
