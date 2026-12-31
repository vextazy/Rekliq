using Avalonia;
using Rekliq.App.Services;

namespace Rekliq.App;

internal static class Program
{
    public static SingleInstance? Instance { get; private set; }

    [STAThread]
    public static void Main(string[] args)
    {
        Instance = SingleInstance.TryAcquire();
        if (Instance is null)
        {
            SingleInstance.NotifyRunning(args);
            return;
        }

        new CrashLog(AppInfo.CrashFile).Watch();
        using (Instance) BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>().UsePlatformDetect().WithInterFont().LogToTrace();
}
