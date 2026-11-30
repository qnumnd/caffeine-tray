using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Windows.Graphics;
using Windows.System;
using WinRT.Interop;
using static Caffeine.Native;

namespace Caffeine;

/// <summary>
/// The tray flyout. Never shown in the taskbar or Alt+Tab; it pops up from the
/// tray icon and hides again when it loses focus.
/// </summary>
public sealed partial class MainWindow : Window
{
    public const string WindowTitle = "Caffeine";
    private const int WidthDip = 340;
    private const int HeightDip = 128;
    private const int MarginDip = 12;

    private static readonly string AssetsDir = Path.Combine(AppContext.BaseDirectory, "Assets");

    private readonly CaffeineService _caffeine;
    private readonly TrayIcon _tray;
    private readonly IntPtr _hwnd;
    private bool _syncing;
    private bool _quitting;
    private long _lastAutoHideTicks;

    public MainWindow()
    {
        InitializeComponent();
        Title = WindowTitle;
        _hwnd = WindowNative.GetWindowHandle(this);

        // Compact, fixed-size, captionless flyout (keeps Win11 border + rounded corners).
        var presenter = OverlappedPresenter.Create();
        presenter.IsResizable = false;
        presenter.IsMaximizable = false;
        presenter.IsMinimizable = false;
        presenter.IsAlwaysOnTop = true;
        presenter.SetBorderAndTitleBar(hasBorder: true, hasTitleBar: false);
        AppWindow.SetPresenter(presenter);
        AppWindow.IsShownInSwitchers = false; // no taskbar button, no Alt+Tab
        AppWindow.SetIcon(Path.Combine(AssetsDir, "Caffeine.ico"));
        AppWindow.Closing += (_, e) =>
        {
            if (_quitting) return;
            e.Cancel = true; // Alt+F4 just hides the flyout
            HideFlyout();
        };
        Activated += OnActivated;

        _tray = new TrayIcon(_hwnd);
        _tray.Invoked += (_, anchor) => ToggleFlyout(anchor);
        _tray.ContextMenuRequested += (_, _) => ShowTrayMenu();
        _tray.ShowRequested += (_, _) => ShowFlyout(null);

        _caffeine = new CaffeineService(DispatcherQueue, TimeSpan.FromSeconds(60));
        _caffeine.StateChanged += (_, _) => SyncUi();
        _caffeine.Enable();
        SyncUi();
    }

    // ---- Flyout show / hide ----

    private void ToggleFlyout(PointInt32 anchor)
    {
        // Clicking the tray icon while the flyout is open first deactivates
        // (and hides) it; don't immediately re-open it in that case.
        if (Environment.TickCount64 - _lastAutoHideTicks < 400) return;
        if (AppWindow.IsVisible) HideFlyout();
        else ShowFlyout(anchor);
    }

    private void ShowFlyout(PointInt32? anchor)
    {
        PlaceNear(anchor);
        Activate();
        SetForegroundWindow(_hwnd);
        AwakeToggle.Focus(FocusState.Pointer); // Space still toggles; no focus ring until Tab
    }

    private void HideFlyout() => AppWindow.Hide();

    private void OnActivated(object sender, WindowActivatedEventArgs args)
    {
        if (args.WindowActivationState == WindowActivationState.Deactivated && AppWindow.IsVisible)
        {
            _lastAutoHideTicks = Environment.TickCount64;
            HideFlyout();
        }
    }

    private void PlaceNear(PointInt32? anchor)
    {
        double scale = GetDpiForWindow(_hwnd) / 96.0;
        int w = (int)(WidthDip * scale), h = (int)(HeightDip * scale), m = (int)(MarginDip * scale);

        var display = anchor is { } a
            ? DisplayArea.GetFromPoint(a, DisplayAreaFallback.Primary)
            : DisplayArea.Primary;
        var work = display.WorkArea;
        var outer = display.OuterBounds;

        // Horizontally centred on the tray icon, clamped to the work area;
        // vertically against whichever edge the taskbar is on.
        int x = anchor is { } p ? p.X - w / 2 : work.X + work.Width - w - m;
        x = Math.Clamp(x, work.X + m, work.X + work.Width - w - m);
        bool taskbarOnTop = work.Y > outer.Y;
        int y = taskbarOnTop ? work.Y + m : work.Y + work.Height - h - m;

        AppWindow.MoveAndResize(new RectInt32(x, y, w, h));
    }

    // ---- Tray right-click menu ----

    private void ShowTrayMenu()
    {
        const uint CmdToggle = 1, CmdQuit = 2;
        var menu = CreatePopupMenu();
        AppendMenu(menu, MF_STRING | (_caffeine.IsEnabled ? MF_CHECKED : 0), CmdToggle, "Keep awake");
        AppendMenu(menu, MF_SEPARATOR, 0, null);
        AppendMenu(menu, MF_STRING, CmdQuit, "Quit Caffeine");

        GetCursorPos(out var pt);
        SetForegroundWindow(_hwnd); // required so the menu closes when clicking elsewhere
        uint cmd = TrackPopupMenuEx(menu, TPM_RETURNCMD | TPM_RIGHTBUTTON | TPM_BOTTOMALIGN, pt.X, pt.Y, _hwnd, IntPtr.Zero);
        PostMessage(_hwnd, WM_NULL, IntPtr.Zero, IntPtr.Zero);
        DestroyMenu(menu);

        if (cmd == CmdToggle) SetEnabled(!_caffeine.IsEnabled);
        else if (cmd == CmdQuit) Quit();
    }

    // ---- State ----

    private void SetEnabled(bool on)
    {
        if (on) _caffeine.Enable();
        else _caffeine.Disable();
    }

    private void SyncUi()
    {
        bool on = _caffeine.IsEnabled;

        _syncing = true;
        AwakeToggle.IsOn = on;
        _syncing = false;

        StatusText.Text = on ? "Keeping your PC awake" : "Sleep is allowed";
        CupIcon.Opacity = on ? 1.0 : 0.4;
        _tray.Update(Path.Combine(AssetsDir, on ? "Caffeine.ico" : "CaffeineOff.ico"),
                     on ? "Caffeine: keeping your PC awake" : "Caffeine: sleep is allowed");
    }

    private void AwakeToggle_Toggled(object sender, RoutedEventArgs e)
    {
        if (!_syncing) SetEnabled(AwakeToggle.IsOn);
    }

    private void Root_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == VirtualKey.Escape) HideFlyout();
    }

    private void Quit_Click(object sender, RoutedEventArgs e) => Quit();

    /// <summary>Caffeinate only lives as long as the app: stop it, remove the icon, exit.</summary>
    private void Quit()
    {
        _quitting = true;
        _caffeine.Dispose();
        _tray.Dispose();
        Close();
        Application.Current.Exit();
    }
}
