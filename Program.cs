using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;

namespace _18._11._26_client_CrossPlatform;

public static class Program
{
    // WinExe в .csproj + классический lifetime = приложение без консольного окна.
    // В Debug-сборке явно создаём консоль, чтобы служебный вывод AppLog был виден.
    [STAThread]
    public static void Main(string[] args)
    {
        OpenDebugConsole();
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            AppLog.Error("app", "Unhandled exception", e.ExceptionObject as Exception);
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            AppLog.Error("app", "Unobserved task exception", e.Exception);
            e.SetObserved();
        };

        AppLog.Info("app", $"Pulse Chat starting ({Environment.OSVersion})");
        try
        {
            BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        }
        finally
        {
            AppLog.Info("app", "Pulse Chat stopped");
        }
    }

    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();

    private static void OpenDebugConsole()
    {
#if DEBUG
        if (!OperatingSystem.IsWindows()) return;
        try
        {
            if (GetConsoleWindow() != IntPtr.Zero) return;
            if (!AllocConsole()) return;
            Console.Title = "Pulse Chat · console";
        }
        catch
        {
            // Консоль — вспомогательный канал, её отсутствие не должно ломать запуск.
        }
#endif
    }

#if DEBUG
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool AllocConsole();

    [DllImport("kernel32.dll")]
    private static extern IntPtr GetConsoleWindow();
#endif
}
