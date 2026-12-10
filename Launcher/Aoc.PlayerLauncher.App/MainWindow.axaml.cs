using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;

namespace Aoc.PlayerLauncher.App;

public sealed partial class MainWindow : Window
{
    /// <summary>Initialize the visual tree and data bindings.</summary>
    public MainWindow() => InitializeComponent();

    /// <summary>Choose an installation through the native folder picker.</summary>
    private async void BrowseFolder(object? sender, RoutedEventArgs args)
    {
        if (DataContext is not LauncherViewModel model || !model.CanEdit) return;
        try
        {
            var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
                { Title = "Wybierz katalog gry", AllowMultiple = false });
            if (folders.Count > 0 && folders[0].TryGetLocalPath() is string path && model.CanEdit)
                await model.SelectDirectoryAsync(path);
        }
        catch (Exception ex) { model.ReportError(ex); }
    }
}
