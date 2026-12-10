using Avalonia;

namespace Aoc.PlayerLauncher.App;

internal static class Program
{
    /// <summary>Start one launcher per Windows session; never terminate an already running game.</summary>
    [STAThread]
    public static void Main(string[] args)
    {
        using var mutex = new Mutex(true, "AgeOfConquest.PlayerLauncher.01", out bool first);
        if (!first) return;
        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        GC.KeepAlive(mutex);
    }

    /// <summary>Configure the independent desktop frontend.</summary>
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>().UsePlatformDetect().LogToTrace();
}
