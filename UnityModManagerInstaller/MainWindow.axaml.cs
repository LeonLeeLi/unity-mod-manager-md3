using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Platform.Storage;
using Material.Colors;
using Material.Icons;
using Material.Icons.Avalonia;
using Material.Styles.Controls;
using UnityModManagerInstaller.Models;
using UnityModManagerInstaller.Services;

namespace UnityModManagerInstaller;

public partial class MainWindow : Window
{
    private readonly List<GameInfoConfig> _games;
    private readonly InstallerAppSettings _settings;
    private InstallationStatus _lastStatus = new();
    private CancellationTokenSource? _updateCheckCts;
    private bool _isBusy = false;
    private bool _isInitializing = true;
    private int _currentPage = 0;
    private bool _isDark = true;
    private int _paletteIndex = 0;

    private static readonly PrimaryColor[] Palettes =
    {
        PrimaryColor.DeepPurple,
        PrimaryColor.Blue,
        PrimaryColor.Teal,
        PrimaryColor.Green,
        PrimaryColor.Pink
    };

    public MainWindow()
    {
        InitializeComponent();

        _settings = InstallerSettingsService.Load();
        LocalizationService.Initialize(_settings.Language);
        LocalizationService.LanguageChanged += ApplyLocalization;

        LanguageComboBox.ItemsSource = LocalizationService.AvailableLanguages;
        var langIdx = LocalizationService.AvailableLanguages
            .ToList()
            .FindIndex(l => l.Code.Equals(LocalizationService.CurrentLanguageCode, StringComparison.OrdinalIgnoreCase));
        LanguageComboBox.SelectedIndex = langIdx >= 0 ? langIdx : 0;

        AutoCheckUpdatesBox.IsChecked = _settings.AutoCheckUpdates;

        _games = GameConfigService.LoadConfigs();
        GameComboBox.ItemsSource = _games;
        if (_games.Count > 0)
            GameComboBox.SelectedIndex = 0;

        _isInitializing = false;

        ApplyLocalization();
        AddHandler(DragDrop.DropEvent, OnWindowDrop);
        AppendLog("Unity Mod Manager MD3 Installer ready.");
        TryAutoDetectCurrentGame();
    }

    private GameInfoConfig? SelectedGame => GameComboBox.SelectedItem as GameInfoConfig;

    private void ApplyLocalization()
    {
        Title = LocalizationService.T("app.title");
        NavInstallLabel.Text = LocalizationService.T("nav.install");
        NavModsLabel.Text = LocalizationService.T("nav.mods");
        NavLogsLabel.Text = LocalizationService.T("nav.logs");

        ToolTip.SetTip(ThemeToggleBtn, LocalizationService.T("tooltip.theme"));
        ToolTip.SetTip(PaletteCycleBtn, LocalizationService.T("tooltip.palette"));
        ToolTip.SetTip(LanguageComboBox, LocalizationService.T("tooltip.language"));

        GameTargetTitle.Text = LocalizationService.T("install.gameTarget");
        AutoDetectBtnText.Text = LocalizationService.T("install.autoDetect");
        BrowseBtnText.Text = LocalizationService.T("install.browse");
        GameFolderBox.Watermark = LocalizationService.T("install.folderWatermark");

        InspectionTitle.Text = LocalizationService.T("install.statusTitle");
        ManagedPathLabel.Text = LocalizationService.T("install.managedPath");
        UmmVersionLabel.Text = LocalizationService.T("install.ummVersion");
        ChannelLabel.Text = LocalizationService.T("install.channel");
        BackupLabel.Text = LocalizationService.T("install.backup");
        UpdateStatusLabel.Text = LocalizationService.T("install.updateStatus");
        AutoCheckUpdatesBox.Content = LocalizationService.T("install.autoCheck");
        CheckUpdateBtnText.Text = LocalizationService.T("install.checkNow");
        RestoreButtonText.Text = LocalizationService.T("install.btnRestore");

        InstallModZipBtnText.Text = LocalizationService.T("mods.installZip");
        RefreshModsBtnText.Text = LocalizationService.T("mods.refresh");
        DropTipText.Text = LocalizationService.T("mods.dropTip");

        LoadGameLogBtnText.Text = LocalizationService.T("logs.loadGameLog");
        ClearLogBtn.Content = LocalizationService.T("logs.clear");

        UpdatePageHeader();
        UpdateInspectionLabels();
        if (_currentPage == 1)
            RefreshModsList();
    }

    private void UpdatePageHeader()
    {
        switch (_currentPage)
        {
            case 1:
                PageTitleText.Text = LocalizationService.T("page.mods.title");
                PageSubtitleText.Text = LocalizationService.T("page.mods.subtitle");
                break;
            case 2:
                PageTitleText.Text = LocalizationService.T("page.logs.title");
                PageSubtitleText.Text = LocalizationService.T("page.logs.subtitle");
                break;
            default:
                PageTitleText.Text = LocalizationService.T("page.install.title");
                PageSubtitleText.Text = LocalizationService.T("page.install.subtitle");
                break;
        }
    }

    private void AppendLog(string message)
    {
        var line = $"[{DateTime.Now:HH:mm:ss}] {message}";
        LogTextBox.Text = string.IsNullOrEmpty(LogTextBox.Text)
            ? line
            : LogTextBox.Text + Environment.NewLine + line;
    }

    private void OnLanguageSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_isInitializing) return;
        if (LanguageComboBox.SelectedItem is LanguageOption opt)
        {
            _settings.Language = opt.Code;
            InstallerSettingsService.Save(_settings);
            LocalizationService.SetLanguage(opt.Code);
        }
    }

    private void OnAutoCheckChanged(object? sender, RoutedEventArgs e)
    {
        if (_isInitializing) return;
        _settings.AutoCheckUpdates = AutoCheckUpdatesBox.IsChecked == true;
        InstallerSettingsService.Save(_settings);
        if (_settings.AutoCheckUpdates && _lastStatus.HasUmmDll)
            _ = CheckChannelUpdateAsync();
    }

    private void OnNavInstallClick(object? sender, RoutedEventArgs e)
    {
        _currentPage = 0;
        InstallPage.IsVisible = true;
        ModsPage.IsVisible = false;
        LogsPage.IsVisible = false;
        UpdatePageHeader();
    }

    private void OnNavModsClick(object? sender, RoutedEventArgs e)
    {
        _currentPage = 1;
        InstallPage.IsVisible = false;
        ModsPage.IsVisible = true;
        LogsPage.IsVisible = false;
        UpdatePageHeader();
        RefreshModsList();
    }

    private void OnNavLogsClick(object? sender, RoutedEventArgs e)
    {
        _currentPage = 2;
        InstallPage.IsVisible = false;
        ModsPage.IsVisible = false;
        LogsPage.IsVisible = true;
        UpdatePageHeader();
    }

    private void OnToggleThemeClick(object? sender, RoutedEventArgs e)
    {
        _isDark = !_isDark;
        ThemeIcon.Kind = _isDark ? MaterialIconKind.WeatherNight : MaterialIconKind.WhiteBalanceSunny;
        (Application.Current as App)?.SetTheme(_isDark, Palettes[_paletteIndex]);
    }

    private void OnCyclePaletteClick(object? sender, RoutedEventArgs e)
    {
        _paletteIndex = (_paletteIndex + 1) % Palettes.Length;
        (Application.Current as App)?.SetTheme(_isDark, Palettes[_paletteIndex]);
        AppendLog($"Switched accent palette to {Palettes[_paletteIndex]}.");
    }

    private void OnGameSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_isInitializing) return;
        TryAutoDetectCurrentGame();
    }

    private void OnFolderTextChanged(object? sender, TextChangedEventArgs e)
    {
        if (_isInitializing) return;
        RefreshInspection();
    }

    private void OnAutoDetectClick(object? sender, RoutedEventArgs e)
    {
        TryAutoDetectCurrentGame(verbose: true);
    }

    private void TryAutoDetectCurrentGame(bool verbose = false)
    {
        if (SelectedGame == null) return;
        var detected = SteamLibraryScanner.AutoDetectGameFolder(SelectedGame);
        if (detected != null)
        {
            GameFolderBox.Text = detected;
            AppendLog($"Auto-detected '{SelectedGame.Name}' at: {detected}");
        }
        else if (verbose)
        {
            AppendLog($"Could not auto-detect '{SelectedGame.Name}' in Steam libraries.");
        }
        RefreshInspection();
    }

    private async void OnBrowseFolderClick(object? sender, RoutedEventArgs e)
    {
        var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = "Select Unity Game Directory",
            AllowMultiple = false
        });
        if (folders.Count > 0)
        {
            GameFolderBox.Text = folders[0].Path.LocalPath;
            RefreshInspection();
        }
    }

    private void RefreshInspection()
    {
        if (SelectedGame == null || string.IsNullOrWhiteSpace(GameFolderBox.Text))
        {
            _lastStatus = new InstallationStatus();
            UpdateInspectionLabels();
            UpdateStatusText.Text = LocalizationService.T("status.checkSkipped");
            return;
        }

        _lastStatus = AssemblyInjectorService.Inspect(GameFolderBox.Text.Trim(), SelectedGame);
        UpdateInspectionLabels();

        if (_settings.AutoCheckUpdates && _lastStatus.HasUmmDll && _lastStatus.InstalledChannel != UmmChannel.None)
        {
            _ = CheckChannelUpdateAsync();
        }
        else
        {
            UpdateStatusText.Text = LocalizationService.T("status.checkSkipped");
        }
    }

    private void UpdateInspectionLabels()
    {
        if (!_lastStatus.ManagedDirFound)
        {
            StatusSummaryText.Text = string.IsNullOrWhiteSpace(GameFolderBox.Text)
                ? LocalizationService.T("status.selectFolder")
                : _lastStatus.StatusSummary;
            ManagedPathText.Text = string.IsNullOrWhiteSpace(GameFolderBox.Text) ? "-" : LocalizationService.T("status.notFound");
            InstalledVersionText.Text = LocalizationService.T("status.notInstalled");
            InstalledChannelText.Text = LocalizationService.T("status.channelUnknown");
            BackupStatusText.Text = LocalizationService.T("status.none");
        }
        else
        {
            StatusSummaryText.Text = _lastStatus.StatusSummary;
            ManagedPathText.Text = _lastStatus.ManagedDir;
            InstalledVersionText.Text = _lastStatus.HasUmmDll ? _lastStatus.InstalledVersion : LocalizationService.T("status.notInstalled");
            InstalledChannelText.Text = _lastStatus.InstalledChannel switch
            {
                UmmChannel.Md3 => LocalizationService.T("status.channelMd3") + (string.IsNullOrEmpty(_lastStatus.InstalledShortSha) ? "" : $" ({_lastStatus.InstalledShortSha})"),
                UmmChannel.Legacy => LocalizationService.T("status.channelLegacy") + (string.IsNullOrEmpty(_lastStatus.InstalledShortSha) ? "" : $" ({_lastStatus.InstalledShortSha})"),
                _ => LocalizationService.T("status.channelUnknown")
            };
            BackupStatusText.Text = _lastStatus.HasBackup ? LocalizationService.T("status.backupAvailable") : LocalizationService.T("status.none");
        }

        InstallMd3ButtonText.Text = (_lastStatus.IsInjected && _lastStatus.InstalledChannel == UmmChannel.Md3)
            ? LocalizationService.T("install.btnMd3Update")
            : LocalizationService.T("install.btnMd3Install");

        InstallLegacyButtonText.Text = (_lastStatus.IsInjected && _lastStatus.InstalledChannel == UmmChannel.Legacy)
            ? LocalizationService.T("install.btnLegacyUpdate")
            : LocalizationService.T("install.btnLegacyInstall");

        SetActionButtonsEnabled();
    }

    private void SetActionButtonsEnabled()
    {
        InstallMd3Button.IsEnabled = !_isBusy && _lastStatus.ManagedDirFound;
        InstallLegacyButton.IsEnabled = !_isBusy && _lastStatus.ManagedDirFound;
        RestoreButton.IsEnabled = !_isBusy && _lastStatus.HasBackup;
        CheckUpdateBtn.IsEnabled = !_isBusy && _lastStatus.HasUmmDll && _lastStatus.InstalledChannel != UmmChannel.None;
    }

    private async void OnCheckUpdateClick(object? sender, RoutedEventArgs e)
    {
        await CheckChannelUpdateAsync();
    }

    private async Task CheckChannelUpdateAsync()
    {
        if (!_lastStatus.HasUmmDll || _lastStatus.InstalledChannel == UmmChannel.None)
        {
            UpdateStatusText.Text = LocalizationService.T("status.checkSkipped");
            return;
        }

        _updateCheckCts?.Cancel();
        _updateCheckCts = new CancellationTokenSource();
        var ct = _updateCheckCts.Token;
        var channel = _lastStatus.InstalledChannel;

        UpdateStatusText.Text = LocalizationService.T("status.checking");
        try
        {
            var meta = await RemoteUmmService.FetchMetadataAsync(channel, ct);
            if (ct.IsCancellationRequested || meta == null) return;

            var tag = RemoteUmmService.GetChannelTag(channel);
            if (!string.IsNullOrWhiteSpace(meta.Sha256) &&
                !string.Equals(meta.Sha256, _lastStatus.InstalledDllSha256, StringComparison.OrdinalIgnoreCase))
            {
                UpdateStatusText.Text = LocalizationService.Tf("status.updateAvailable", tag, meta.ShortSha);
                AppendLog($"Update available for {tag}: commit {meta.ShortSha} (built {meta.BuiltAt}).");
            }
            else
            {
                UpdateStatusText.Text = LocalizationService.Tf("status.upToDate", $"{tag} @ {meta.ShortSha}");
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            UpdateStatusText.Text = LocalizationService.Tf("status.checkFailed", ex.Message);
            AppendLog($"[Warning] Update check failed for {RemoteUmmService.GetChannelTag(channel)}: {ex.Message}");
        }
    }

    private async void OnInstallMd3Click(object? sender, RoutedEventArgs e)
    {
        await InstallChannelAsync(UmmChannel.Md3);
    }

    private async void OnInstallLegacyClick(object? sender, RoutedEventArgs e)
    {
        await InstallChannelAsync(UmmChannel.Legacy);
    }

    private async Task InstallChannelAsync(UmmChannel channel)
    {
        if (SelectedGame == null || string.IsNullOrWhiteSpace(GameFolderBox.Text) || _isBusy) return;

        _isBusy = true;
        SetActionButtonsEnabled();

        var folder = GameFolderBox.Text.Trim();
        var game = SelectedGame;
        var prevBtnText = channel == UmmChannel.Md3 ? InstallMd3ButtonText.Text : InstallLegacyButtonText.Text;
        if (channel == UmmChannel.Md3) InstallMd3ButtonText.Text = LocalizationService.T("install.downloading");
        else InstallLegacyButtonText.Text = LocalizationService.T("install.downloading");

        try
        {
            string? downloadedDll = null;
            RemoteChannelMetadata? meta = null;

            try
            {
                var res = await RemoteUmmService.DownloadCoreDllAsync(channel, AppendLog);
                downloadedDll = res.LocalDllPath;
                meta = res.Meta;
            }
            catch (Exception ex)
            {
                if (channel == UmmChannel.Legacy)
                {
                    AppendLog($"[Error] Failed to download upstream Legacy UMM: {ex.Message}");
                    return;
                }
                AppendLog($"[Warning] Could not fetch remote MD3 nightly ({ex.Message}); falling back to bundled MD3 Payload.");
            }

            AssemblyInjectorService.Install(folder, game, AppendLog, channel, downloadedDll, meta);
            RefreshInspection();
        }
        catch (Exception ex)
        {
            AppendLog($"[Error] Install ({channel}) failed: {ex.Message}");
        }
        finally
        {
            _isBusy = false;
            if (channel == UmmChannel.Md3) InstallMd3ButtonText.Text = prevBtnText;
            else InstallLegacyButtonText.Text = prevBtnText;
            UpdateInspectionLabels();
        }
    }

    private void OnRestoreClick(object? sender, RoutedEventArgs e)
    {
        if (SelectedGame == null || string.IsNullOrWhiteSpace(GameFolderBox.Text)) return;
        try
        {
            AssemblyInjectorService.Restore(GameFolderBox.Text.Trim(), SelectedGame, AppendLog);
            RefreshInspection();
        }
        catch (Exception ex)
        {
            AppendLog($"[Error] Restore failed: {ex.Message}");
        }
    }

    private void OnRefreshModsClick(object? sender, RoutedEventArgs e)
    {
        RefreshModsList();
    }

    private async void OnInstallModZipClick(object? sender, RoutedEventArgs e)
    {
        if (SelectedGame == null || string.IsNullOrWhiteSpace(GameFolderBox.Text))
        {
            AppendLog("Select a valid game folder before installing mods.");
            return;
        }

        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Select Mod .zip Archive",
            AllowMultiple = true,
            FileTypeFilter = new[] { new FilePickerFileType("Zip Archives") { Patterns = new[] { "*.zip" } } }
        });

        foreach (var file in files)
        {
            try
            {
                ModPackageService.InstallModZip(file.Path.LocalPath, GameFolderBox.Text.Trim(), SelectedGame, AppendLog);
            }
            catch (Exception ex)
            {
                AppendLog($"[Error] Failed to install {file.Name}: {ex.Message}");
            }
        }
        RefreshModsList();
    }

    private void OnWindowDrop(object? sender, DragEventArgs e)
    {
        if (SelectedGame == null || string.IsNullOrWhiteSpace(GameFolderBox.Text)) return;
        var files = e.Data.GetFiles();
        if (files == null) return;

        foreach (var item in files)
        {
            var path = item.Path.LocalPath;
            if (path.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    ModPackageService.InstallModZip(path, GameFolderBox.Text.Trim(), SelectedGame, AppendLog);
                }
                catch (Exception ex)
                {
                    AppendLog($"[Error] Drop install failed: {ex.Message}");
                }
            }
        }
        RefreshModsList();
    }

    private void RefreshModsList()
    {
        ModsListPanel.Children.Clear();
        if (SelectedGame == null || string.IsNullOrWhiteSpace(GameFolderBox.Text))
        {
            ModsListPanel.Children.Add(new TextBlock { Text = LocalizationService.T("mods.selectFirst"), Opacity = 0.7 });
            return;
        }

        var folder = GameFolderBox.Text.Trim();
        var mods = ModPackageService.LoadInstalledMods(folder, SelectedGame);
        if (mods.Count == 0)
        {
            ModsListPanel.Children.Add(new TextBlock { Text = LocalizationService.T("mods.empty"), Opacity = 0.7 });
            return;
        }

        foreach (var mod in mods)
        {
            var card = new Card
            {
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(16, 12)
            };

            var row = new Grid
            {
                ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto"),
                VerticalAlignment = VerticalAlignment.Center
            };

            var infoStack = new StackPanel { Spacing = 2 };
            infoStack.Children.Add(new TextBlock { Text = $"{mod.DisplayName}  v{mod.Version}", FontWeight = Avalonia.Media.FontWeight.SemiBold, FontSize = 14 });
            infoStack.Children.Add(new TextBlock { Text = $"ID: {mod.Id} • Author: {mod.Author}", Opacity = 0.7, FontSize = 12 });
            Grid.SetColumn(infoStack, 0);

            var toggle = new ToggleSwitch
            {
                IsChecked = mod.Enabled,
                OnContent = LocalizationService.T("mods.enabled"),
                OffContent = LocalizationService.T("mods.disabled"),
                Margin = new Thickness(12, 0)
            };
            toggle.IsCheckedChanged += (_, _) =>
            {
                var enabled = toggle.IsChecked == true;
                ModPackageService.SetModEnabled(folder, mod.Id, enabled);
                AppendLog($"Set mod '{mod.DisplayName}' enabled = {enabled}.");
            };
            Grid.SetColumn(toggle, 1);

            var delBtn = new Button
            {
                Content = new MaterialIcon { Kind = MaterialIconKind.DeleteOutline, Width = 18, Height = 18 },
                CornerRadius = new CornerRadius(18),
                Width = 36,
                Height = 36
            };
            delBtn.Classes.Add("flat");
            delBtn.Click += (_, _) =>
            {
                ModPackageService.UninstallMod(mod, AppendLog);
                RefreshModsList();
            };
            Grid.SetColumn(delBtn, 2);

            row.Children.Add(infoStack);
            row.Children.Add(toggle);
            row.Children.Add(delBtn);
            card.Content = row;
            ModsListPanel.Children.Add(card);
        }
    }

    private void OnLoadGameLogClick(object? sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(GameFolderBox.Text)) return;
        var text = ModPackageService.ReadGameUmmLog(GameFolderBox.Text.Trim());
        LogTextBox.Text = string.IsNullOrEmpty(text) ? LocalizationService.T("logs.notFound") : text;
    }

    private void OnClearLogClick(object? sender, RoutedEventArgs e)
    {
        LogTextBox.Text = string.Empty;
    }
}
