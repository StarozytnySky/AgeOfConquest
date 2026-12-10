using System.Diagnostics;

namespace Aoc.PlayerLauncher.Core;

/// <summary>Creates explicit Unity player arguments and runs the executable directly.</summary>
public static class GameProcess
{
    /// <summary>Use typed display options only; never invoke a shell or accept arbitrary arguments.</summary>
    public static ProcessStartInfo CreateStartInfo(GameInstallation installation, LauncherSettings settings, string logPath)
    {
        settings = settings.Normalize();
        var info = new ProcessStartInfo(installation.Executable) { WorkingDirectory = installation.Root, UseShellExecute = false };
        info.ArgumentList.Add("-logFile");
        info.ArgumentList.Add(Path.GetFullPath(logPath));
        if (settings.Width > 0)
        {
            info.ArgumentList.Add("-screen-width"); info.ArgumentList.Add(settings.Width.ToString(System.Globalization.CultureInfo.InvariantCulture));
            info.ArgumentList.Add("-screen-height"); info.ArgumentList.Add(settings.Height.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }
        if (settings.DisplayMode != "default")
        {
            info.ArgumentList.Add("-screen-fullscreen"); info.ArgumentList.Add(settings.DisplayMode == "fullscreen" ? "1" : "0");
        }
        return info;
    }

    /// <summary>Detect an existing game process, conservatively blocking if its image is inaccessible.</summary>
    public static bool IsRunning(GameInstallation installation)
    {
        var processes = Process.GetProcessesByName(Path.GetFileNameWithoutExtension(GameInstallation.ExecutableName));
        try
        {
            foreach (var process in processes)
            {
                try
                {
                    if (!process.HasExited && string.Equals(process.MainModule?.FileName, installation.Executable,
                            StringComparison.OrdinalIgnoreCase)) return true;
                }
                catch (System.ComponentModel.Win32Exception) { return true; }
                catch (InvalidOperationException) { }
            }
        }
        finally { foreach (var process in processes) process.Dispose(); }
        return false;
    }

    /// <summary>Start a Windows x64 player and return its observable process handle.</summary>
    public static Process Start(GameInstallation installation, LauncherSettings settings, string logPath)
    {
        if (!OperatingSystem.IsWindows() || !Environment.Is64BitOperatingSystem)
            throw new PlatformNotSupportedException("The game requires Windows x64.");
        if (IsRunning(installation)) throw new InvalidOperationException("The game is already running.");
        return Process.Start(CreateStartInfo(installation, settings, logPath)) ?? throw new InvalidOperationException("Unable to start the game.");
    }
}
