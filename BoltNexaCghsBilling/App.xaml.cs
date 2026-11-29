using System.IO;
using System.Windows;

namespace BoltNexaCghsBilling;

public partial class App : Application
{
    private static readonly string LogFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "startup.log");

    public static void Log(string msg)
    {
        try
        {
            File.AppendAllText(LogFile, $"[{DateTime.Now:HH:mm:ss.fff}] {msg}\n");
        }
        catch { }
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        Log("App.OnStartup called");
        base.OnStartup(e);

        DispatcherUnhandledException += (s, args) =>
        {
            Log($"DispatcherUnhandledException: {args.Exception.Message}\n{args.Exception.StackTrace}\nInner: {args.Exception.InnerException?.Message}");
            MessageBox.Show($"Application Error:\n{args.Exception.Message}\n\nDetails:\n{args.Exception.InnerException?.Message}",
                "BoltNexa CGHS Billing Error", MessageBoxButton.OK, MessageBoxImage.Error);
            args.Handled = true;
        };

        AppDomain.CurrentDomain.UnhandledException += (s, args) =>
        {
            if (args.ExceptionObject is Exception ex)
            {
                Log($"AppDomain.UnhandledException: {ex.Message}\n{ex.StackTrace}\nInner: {ex.InnerException?.Message}");
                MessageBox.Show($"Critical Startup Error:\n{ex.Message}",
                    "BoltNexa CGHS Billing Fatal Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        };

        Log("App.OnStartup setup finished");
    }

    protected override void OnExit(ExitEventArgs e)
    {
        Log($"App.OnExit called with exit code: {e.ApplicationExitCode}");
        base.OnExit(e);
    }
}
