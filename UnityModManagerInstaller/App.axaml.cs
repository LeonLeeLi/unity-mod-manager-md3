using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Material.Styles.Themes;
using Material.Styles.Themes.Base;

namespace UnityModManagerInstaller;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow();
        }

        base.OnFrameworkInitializationCompleted();
    }

    public void SetTheme(bool isDark, Material.Colors.PrimaryColor primary)
    {
        var materialTheme = this.LocateMaterialTheme<MaterialTheme>();
        materialTheme.BaseTheme = isDark ? BaseThemeMode.Dark : BaseThemeMode.Light;
        materialTheme.PrimaryColor = primary;
    }
}
