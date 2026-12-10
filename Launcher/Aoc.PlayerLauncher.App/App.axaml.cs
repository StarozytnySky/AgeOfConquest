using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;

namespace Aoc.PlayerLauncher.App;

public sealed partial class App : Application
{
    /// <summary>Load the launcher theme.</summary>
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    /// <summary>Create the standalone launcher window and its local view model.</summary>
    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            desktop.MainWindow = new MainWindow { DataContext = new LauncherViewModel() };
        base.OnFrameworkInitializationCompleted();
    }
}
