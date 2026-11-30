using System.Runtime.InteropServices;
using Windows.Graphics;
using static Caffeine.Native;

namespace Caffeine;

/// <summary>
/// Notification-area icon owned by an existing window. Messages for it are
/// received by subclassing that window, so no extra hidden window is needed.
/// </summary>
internal sealed class TrayIcon : IDisposable
{
    /// <summary>Posted by a second instance to ask the running one to show its flyout.</summary>
    public static readonly uint ShowFlyoutMessage = RegisterWindowMessage("Caffeine.ShowFlyout");
    private static readonly uint TaskbarCreatedMessage = RegisterWindowMessage("TaskbarCreated");
    private const uint CallbackMessage = WM_APP + 1;

    private readonly IntPtr _hwnd;
    private readonly SUBCLASSPROC _proc; // keep the delegate alive
    private IntPtr _icon;
    private string _tip = "Caffeine";
    private bool _added;

    public event EventHandler<PointInt32>? Invoked;              // left click / Enter
    public event EventHandler<PointInt32>? ContextMenuRequested; // right click / Shift+F10
    public event EventHandler? ShowRequested;                     // second instance launched

    public TrayIcon(IntPtr hwnd)
    {
        _hwnd = hwnd;
        _proc = WndProc;
        SetWindowSubclass(_hwnd, _proc, 1, 0);
    }

    public void Update(string iconPath, string tip)
    {
        uint dpi = GetDpiForWindow(_hwnd);
        int size = GetSystemMetricsForDpi(SM_CXSMICON, dpi == 0 ? 96 : dpi);
        var newIcon = LoadImage(IntPtr.Zero, iconPath, IMAGE_ICON, size, size, LR_LOADFROMFILE);
        var oldIcon = _icon;
        _icon = newIcon;
        _tip = tip;

        var data = CreateData();
        if (_added) Shell_NotifyIcon(NIM_MODIFY, ref data);
        else Add();

        if (oldIcon != IntPtr.Zero) DestroyIcon(oldIcon);
    }

    private void Add()
    {
        var data = CreateData();
        _added = Shell_NotifyIcon(NIM_ADD, ref data);
        data.uTimeoutOrVersion = NOTIFYICON_VERSION_4;
        Shell_NotifyIcon(NIM_SETVERSION, ref data);
    }

    private NOTIFYICONDATA CreateData() => new()
    {
        cbSize = (uint)Marshal.SizeOf<NOTIFYICONDATA>(),
        hWnd = _hwnd,
        uID = 1,
        uFlags = NIF_MESSAGE | NIF_ICON | NIF_TIP | NIF_SHOWTIP,
        uCallbackMessage = CallbackMessage,
        hIcon = _icon,
        szTip = _tip,
        szInfo = "",
        szInfoTitle = "",
    };

    private IntPtr WndProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam, UIntPtr id, UIntPtr refData)
    {
        if (msg == CallbackMessage)
        {
            // NOTIFYICON_VERSION_4: LOWORD(lParam) = event, wParam = anchor x/y.
            uint ev = (uint)(lParam.ToInt64() & 0xFFFF);
            long w = wParam.ToInt64();
            var anchor = new PointInt32((short)(w & 0xFFFF), (short)((w >> 16) & 0xFFFF));
            switch (ev)
            {
                case NIN_SELECT:
                case NIN_KEYSELECT:
                    Invoked?.Invoke(this, anchor);
                    break;
                case WM_CONTEXTMENU:
                    ContextMenuRequested?.Invoke(this, anchor);
                    break;
            }
            return IntPtr.Zero;
        }
        if (msg == ShowFlyoutMessage)
        {
            ShowRequested?.Invoke(this, EventArgs.Empty);
            return IntPtr.Zero;
        }
        if (msg == TaskbarCreatedMessage)
        {
            // Explorer restarted: our icon is gone, add it back.
            _added = false;
            Add();
        }
        return DefSubclassProc(hWnd, msg, wParam, lParam);
    }

    public void Dispose()
    {
        if (_added)
        {
            var data = CreateData();
            Shell_NotifyIcon(NIM_DELETE, ref data);
            _added = false;
        }
        RemoveWindowSubclass(_hwnd, _proc, 1);
        if (_icon != IntPtr.Zero) { DestroyIcon(_icon); _icon = IntPtr.Zero; }
    }
}
