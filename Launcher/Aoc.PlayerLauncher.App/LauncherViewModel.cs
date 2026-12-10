using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Aoc.PlayerLauncher.Core;

namespace Aoc.PlayerLauncher.App;

/// <summary>UI state and operations for a local player installation.</summary>
public sealed class LauncherViewModel : INotifyPropertyChanged
{
    private readonly LocalStorage storage = new();
    private readonly UiCommand[] commands;
    private GameInstallation? installation;
    private bool busy, running, verifying;
    private int progress, resolutionIndex, displayIndex;
    private string directoryText = "", activity = "", installStatus = "Nie wybrano katalogu gry.";
    private static readonly (int Width, int Height)[] Sizes = [(0, 0), (1280, 720), (1920, 1080), (2560, 1440), (3840, 2160), (2560, 1080), (3440, 1440)];
    private static readonly string[] Modes = ["default", "windowed", "fullscreen"];
    public string[] Resolutions { get; } = ["Domyślna", "1280 × 720", "1920 × 1080", "2560 × 1440", "3840 × 2160", "2560 × 1080", "3440 × 1440"];
    public string[] DisplayModes { get; } = ["Domyślny", "Okno", "Pełny ekran"];
    public string Changelog { get; }
    public string LauncherVersion => "v" + (typeof(LauncherViewModel).Assembly.GetName().Version?.ToString(3) ?? "unknown");
    public string GameVersion => installation is null ? "Brak instalacji" : "Gra " + installation.Version;
    public string InstallStatus { get => installStatus; private set => Set(ref installStatus, value); }
    public string DirectoryText { get => directoryText; set { if (Set(ref directoryText, value)) RefreshCommands(); } }
    public string Activity { get => activity; private set => Set(ref activity, value); }
    public int ResolutionIndex { get => resolutionIndex; set => Set(ref resolutionIndex, value); }
    public int DisplayIndex { get => displayIndex; set => Set(ref displayIndex, value); }
    public int Progress { get => progress; private set => Set(ref progress, value); }
    public bool Verifying { get => verifying; private set => Set(ref verifying, value); }
    public bool CanEdit => !busy && !running;
    public string PlayLabel => running ? "GRA URUCHOMIONA" : "GRAJ";
    public ICommand PlayCommand { get; }
    public ICommand VerifyCommand { get; }
    public ICommand DiscoverCommand { get; }
    public ICommand ApplyCommand { get; }
    public ICommand SaveCommand { get; }
    public ICommand LogsCommand { get; }
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Build command bindings, load preferences and find the local player.</summary>
    public LauncherViewModel()
    {
        var play = new UiCommand(PlayAsync, () => CanEdit && HasAppliedPath, ReportError);
        var verify = new UiCommand(VerifyAsync, () => CanEdit && HasAppliedPath, ReportError);
        var discover = new UiCommand(DiscoverAsync, () => CanEdit, ReportError);
        var apply = new UiCommand(() => SelectDirectoryAsync(DirectoryText), () => CanEdit && !string.IsNullOrWhiteSpace(DirectoryText), ReportError);
        var save = new UiCommand(() => { SaveSettings(); Activity = "Ustawienia zapisane."; return Task.CompletedTask; }, () => CanEdit, ReportError);
        var logs = new UiCommand(OpenLogsAsync, () => true, ReportError);
        commands = [play, verify, discover, apply, save, logs];
        PlayCommand = play; VerifyCommand = verify; DiscoverCommand = discover; ApplyCommand = apply; SaveCommand = save; LogsCommand = logs;
        using var stream = typeof(LauncherViewModel).Assembly.GetManifestResourceStream("Aoc.Changelog");
        using var reader = stream is null ? null : new StreamReader(stream);
        Changelog = reader?.ReadToEnd() ?? "Changelog unavailable.";
        try
        {
            var settings = storage.Load();
            ResolutionIndex = Math.Max(0, Array.IndexOf(Sizes, (settings.Width, settings.Height)));
            DisplayIndex = Math.Max(0, Array.IndexOf(Modes, settings.DisplayMode));
            string? path = settings.GameDirectory ?? GameInstallation.Discover(AppContext.BaseDirectory);
            if (path is not null) { DirectoryText = path; SetInstallation(GameInstallation.Open(path)); }
            else Activity = "Najpierw zbuduj grę Windows lub wskaż gotową instalację.";
        }
        catch (Exception ex) { ReportError(ex); }
    }

    private bool HasAppliedPath => installation != null && string.Equals(DirectoryText, installation.Root, StringComparison.OrdinalIgnoreCase);

    /// <summary>Validate a selected folder and persist it only after successful validation.</summary>
    public async Task SelectDirectoryAsync(string path)
    {
        if (!CanEdit) return;
        SetBusy(true);
        try
        {
            DirectoryText = path;
            SetInstallation(null);
            var result = await Task.Run(() => GameInstallation.Open(path));
            SetInstallation(result);
            SaveSettings();
            Activity = "Wybrano instalację gry.";
        }
        catch (Exception ex) { ReportError(ex); }
        finally { SetBusy(false); }
    }

    /// <summary>Search only known layouts near this launcher.</summary>
    private async Task DiscoverAsync()
    {
        string? path = GameInstallation.Discover(AppContext.BaseDirectory);
        if (path is null) { Activity = "Nie znaleziono gry. Wskaż katalog ręcznie."; return; }
        await SelectDirectoryAsync(path);
    }

    /// <summary>Update the installation presentation and command availability.</summary>
    private void SetInstallation(GameInstallation? value)
    {
        installation = value;
        if (value is not null) DirectoryText = value.Root;
        InstallStatus = value is null ? "Nie wybrano poprawnej instalacji." : value.Manifest is null
            ? "Windows x64 • starsza wersja bez manifestu SHA-256." : "Windows x64 • manifest dostępny; pliki nie są jeszcze zweryfikowane.";
        OnChanged(nameof(GameVersion)); RefreshCommands();
    }

    /// <summary>Verify the declared files off the UI thread and show actionable results.</summary>
    private async Task VerifyAsync()
    {
        SetBusy(true); Verifying = true; Progress = 0;
        try
        {
            var selected = installation!;
            var progressReporter = new Progress<int>(value => Progress = value);
            var result = await Task.Run(async () => await GameInstallation.Open(selected.Root).VerifyAsync(progressReporter));
            Activity = result.Success ? $"Zgodność SHA-256: {result.CheckedFiles} plików." :
                "Weryfikacja nieudana: " + string.Join("; ", result.Problems.Take(3));
            foreach (string problem in result.Problems) storage.Log(problem);
            InstallStatus = result.Success ? "Pliki z manifestu są zgodne (nie jest to podpis cyfrowy)." : "Sprawdzenie plików nie powiodło się.";
        }
        finally { Verifying = false; SetBusy(false); }
    }

    /// <summary>Launch the selected player, monitor its exit and leave the launcher open.</summary>
    private async Task PlayAsync()
    {
        SetBusy(true);
        try
        {
            var selected = GameInstallation.Open(installation!.Root);
            SetInstallation(selected);
            var settings = SaveSettings();
            string log = storage.NewGameLog();
            using var process = GameProcess.Start(selected, settings, log);
            running = true; RefreshCommands();
            Activity = "Gra działa. Log: " + Path.GetFileName(log);
            storage.Log($"Started game PID {process.Id}; log {log}");
            await process.WaitForExitAsync();
            Activity = process.ExitCode == 0 ? "Gra została zamknięta." : $"Gra zakończyła się z kodem {process.ExitCode}. Sprawdź logi.";
            storage.Log($"Game exited with code {process.ExitCode}");
        }
        finally { running = false; SetBusy(false); }
    }

    /// <summary>Save the last valid directory and typed display overrides.</summary>
    private LauncherSettings SaveSettings()
    {
        var size = Sizes[Math.Clamp(ResolutionIndex, 0, Sizes.Length - 1)];
        var settings = new LauncherSettings(installation?.Root, size.Width, size.Height, Modes[Math.Clamp(DisplayIndex, 0, Modes.Length - 1)]);
        storage.Save(settings); return settings;
    }

    /// <summary>Open the local log directory using the operating system file browser.</summary>
    private Task OpenLogsAsync()
    {
        Directory.CreateDirectory(storage.LogsPath);
        using var process = Process.Start(new ProcessStartInfo(storage.LogsPath) { UseShellExecute = true });
        return Task.CompletedTask;
    }

    /// <summary>Report an operation failure without crashing the window.</summary>
    public void ReportError(Exception exception) { Activity = exception.Message; storage.Log(exception.ToString()); }
    private void SetBusy(bool value) { busy = value; RefreshCommands(); }
    private void RefreshCommands()
    {
        OnChanged(nameof(CanEdit)); OnChanged(nameof(PlayLabel));
        foreach (var command in commands) command.Refresh();
    }
    private bool Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value; OnChanged(name); return true;
    }
    private void OnChanged(string? name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

/// <summary>Async UI command with an explicit availability predicate and error handler.</summary>
internal sealed class UiCommand(Func<Task> action, Func<bool> enabled, Action<Exception> onError) : ICommand
{
    public event EventHandler? CanExecuteChanged;
    public bool CanExecute(object? parameter) => enabled();
    public async void Execute(object? parameter)
    {
        if (!CanExecute(parameter)) return;
        try { await action(); } catch (Exception ex) { onError(ex); }
    }
    public void Refresh() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}
