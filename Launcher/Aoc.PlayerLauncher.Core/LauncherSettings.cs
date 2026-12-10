using System.Text.Json;

namespace Aoc.PlayerLauncher.Core;

/// <summary>Local launcher preferences; zero resolution leaves Unity's settings unchanged.</summary>
public sealed record LauncherSettings(string? GameDirectory = null, int Width = 0, int Height = 0,
    string DisplayMode = "default")
{
    /// <summary>Normalize settings from older or manually edited configuration files.</summary>
    public LauncherSettings Normalize()
    {
        bool validResolution = (Width == 0 && Height == 0) ||
            (Width, Height) is (1280, 720) or (1920, 1080) or (2560, 1440) or (3840, 2160) or (2560, 1080) or (3440, 1440);
        return this with
        {
            GameDirectory = string.IsNullOrWhiteSpace(GameDirectory) ? null : GameDirectory.Trim(),
            Width = validResolution ? Width : 0,
            Height = validResolution ? Height : 0,
            DisplayMode = DisplayMode is "windowed" or "fullscreen" ? DisplayMode : "default"
        };
    }
}

/// <summary>Stores local preferences and logs outside the installation directory.</summary>
public sealed class LocalStorage
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    public string DirectoryPath { get; }
    public string SettingsPath => Path.Combine(DirectoryPath, "launcher-settings.json");
    public string LogsPath => Path.Combine(DirectoryPath, "Logs");

    /// <summary>Use the per-user application data folder unless an isolated test path is supplied.</summary>
    public LocalStorage(string? directory = null) => DirectoryPath = directory ?? Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AgeOfConquest", "Launcher");

    /// <summary>Load preferences, surfacing malformed files rather than silently replacing them.</summary>
    public LauncherSettings Load()
    {
        if (!File.Exists(SettingsPath)) return new();
        return (JsonSerializer.Deserialize<LauncherSettings>(File.ReadAllText(SettingsPath), JsonOptions)
            ?? throw new InvalidDataException("Launcher settings are empty.")).Normalize();
    }

    /// <summary>Write a complete temporary file before replacing the previous settings.</summary>
    public void Save(LauncherSettings settings)
    {
        Directory.CreateDirectory(DirectoryPath);
        string temporary = SettingsPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporary, JsonSerializer.Serialize(settings.Normalize(), JsonOptions));
            File.Move(temporary, SettingsPath, true);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }

    /// <summary>Allocate a distinct game log path for this launch.</summary>
    public string NewGameLog()
    {
        Directory.CreateDirectory(LogsPath);
        return Path.Combine(LogsPath, $"game-{DateTime.UtcNow:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}.log");
    }

    /// <summary>Append a diagnostic entry without allowing log failures to break the launcher.</summary>
    public void Log(string message)
    {
        try
        {
            Directory.CreateDirectory(LogsPath);
            File.AppendAllText(Path.Combine(LogsPath, "launcher.log"), $"{DateTimeOffset.UtcNow:O} {message}{Environment.NewLine}");
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}
