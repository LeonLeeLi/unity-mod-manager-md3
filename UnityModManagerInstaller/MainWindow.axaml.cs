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

        _games = GameConfigService.LoadConfigs();
        GameComboBox.ItemsSource = _games;
        if (_games.Count > 0)
            GameComboBox.SelectedIndex = 0;

        AddHandler(DragDrop.DropEvent, OnWindowDrop);
        AppendLog("Unity Mod Manager MD3 Installer ready.");
        TryAutoDetectCurrentGame();
    }

    private GameInfoConfig? SelectedGame => GameComboBox.SelectedItem as GameInfoConfig;

    private void AppendLog(string message)
    {
        var line = $"[{DateTime.Now:HH:mm:ss}] {message}";
        LogTextBox.Text = string.IsNullOrEmpty(LogTextBox.Text)
            ? line
            : LogTextBox.Text + Environment.NewLine + line;
    }

    private void OnNavInstallClick(object? sender, RoutedEventArgs e)
    {
        InstallPage.IsVisible = true;
        ModsPage.IsVisible = false;
        LogsPage.IsVisible = false;
        PageTitleText.Text = "Install Unity Mod Manager";
        PageSubtitleText.Text = "Native Linux & Windows MD3 Installer";
    }

    private void OnNavModsClick(object? sender, RoutedEventArgs e)
    {
        InstallPage.IsVisible = false;
        ModsPage.IsVisible = true;
        LogsPage.IsVisible = false;
        PageTitleText.Text = "Installed Mods";
        PageSubtitleText.Text = "Manage, enable, disable, or install .zip mods";
        RefreshModsList();
    }

    private void OnNavLogsClick(object? sender, RoutedEventArgs e)
    {
        InstallPage.IsVisible = false;
        ModsPage.IsVisible = false;
        LogsPage.IsVisible = true;
        PageTitleText.Text = "Installer & Game Logs";
        PageSubtitleText.Text = "Diagnostic output for injection and runtime loading";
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
        TryAutoDetectCurrentGame();
    }

    private void OnFolderTextChanged(object? sender, TextChangedEventArgs e)
    {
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
            StatusSummaryText.Text = "Select a game folder to inspect.";
            ManagedPathText.Text = "-";
            InstalledVersionText.Text = "Not installed";
            BackupStatusText.Text = "None";
            InstallButton.IsEnabled = false;
            RestoreButton.IsEnabled = false;
            return;
        }

        var status = AssemblyInjectorService.Inspect(GameFolderBox.Text.Trim(), SelectedGame);
        StatusSummaryText.Text = status.StatusSummary;
        ManagedPathText.Text = status.ManagedDirFound ? status.ManagedDir : "Not found";
        InstalledVersionText.Text = status.InstalledVersion;
        BackupStatusText.Text = status.HasBackup ? "Available (.original_)" : "None";
        InstallButton.IsEnabled = status.ManagedDirFound;
        InstallButtonText.Text = status.IsInjected ? "Update UMM (MD3)" : "Install UMM (MD3)";
        RestoreButton.IsEnabled = status.HasBackup;
    }

    private void OnInstallClick(object? sender, RoutedEventArgs e)
    {
        if (SelectedGame == null || string.IsNullOrWhiteSpace(GameFolderBox.Text)) return;
        try
        {
            AssemblyInjectorService.Install(GameFolderBox.Text.Trim(), SelectedGame, AppendLog);
            RefreshInspection();
        }
        catch (Exception ex)
        {
            AppendLog($"[Error] Install failed: {ex.Message}");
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
            ModsListPanel.Children.Add(new TextBlock { Text = "Select a game folder on the Install tab first.", Opacity = 0.7 });
            return;
        }

        var folder = GameFolderBox.Text.Trim();
        var mods = ModPackageService.LoadInstalledMods(folder, SelectedGame);
        if (mods.Count == 0)
        {
            ModsListPanel.Children.Add(new TextBlock { Text = "No mods installed in this game's Mods folder.", Opacity = 0.7 });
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
                OnContent = "Enabled",
                OffContent = "Disabled",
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
        LogTextBox.Text = string.IsNullOrEmpty(text) ? "UnityModManager/Log.txt not found." : text;
    }

    private void OnClearLogClick(object? sender, RoutedEventArgs e)
    {
        LogTextBox.Text = string.Empty;
    }
}
