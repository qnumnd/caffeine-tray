using Microsoft.UI.Xaml;
using static Caffeine.Native;

namespace Caffeine;

public partial class App : Application
{
    private const string WinUIWindowClass = "WinUIDesktopWin32WindowClass";
    private static Mutex? _singleInstance;
    private MainWindow? _window;

    public App()
    {
        InitializeComponent();
        UnhandledException += (_, e) =>
            File.AppendAllText(Path.Combine(Path.GetTempPath(), "Caffeine.log"), $"{DateTime.Now:o} {e.Exception}\n\n");
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        _singleInstance = new Mutex(true, @"Local\Caffeine.SingleInstance.7c1f6a2e", out bool isFirst);
        if (!isFirst)
        {
            // Already running in the tray: ask it to pop up its flyout, then leave.
            var existing = FindWindow(WinUIWindowClass, MainWindow.WindowTitle);
            if (existing != IntPtr.Zero)
            {
                // We were just launched by the user, so we may take the foreground;
                // pass that right on so the flyout can activate.
                GetWindowThreadProcessId(existing, out uint pid);
                AllowSetForegroundWindow(pid);
                PostMessage(existing, TrayIcon.ShowFlyoutMessage, IntPtr.Zero, IntPtr.Zero);
            }
            Exit();
            return;
        }

        // Tray-only: the window stays hidden until the tray icon is clicked.
        _window = new MainWindow();
    }
}
