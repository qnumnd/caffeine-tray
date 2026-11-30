using System.Runtime.InteropServices;
using Microsoft.UI.Dispatching;

namespace Caffeine;

/// <summary>
/// Keeps the PC awake. Same mechanism as Caffeine.ps1 (press the unused F15 key
/// every <c>interval</c>), plus SetThreadExecutionState so Windows' power
/// manager is told explicitly not to sleep or turn off the display.
/// </summary>
public sealed class CaffeineService : IDisposable
{
    private readonly DispatcherQueueTimer _timer;

    public bool IsEnabled { get; private set; }

    public event EventHandler? StateChanged;

    public CaffeineService(DispatcherQueue dispatcher, TimeSpan interval)
    {
        _timer = dispatcher.CreateTimer();
        _timer.Interval = interval;
        _timer.IsRepeating = true;
        _timer.Tick += (_, _) => PressF15();
    }

    public void Enable()
    {
        if (IsEnabled) return;
        SetThreadExecutionState(ES_CONTINUOUS | ES_SYSTEM_REQUIRED | ES_DISPLAY_REQUIRED);
        PressF15();
        _timer.Start();
        IsEnabled = true;
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Disable()
    {
        if (!IsEnabled) return;
        _timer.Stop();
        SetThreadExecutionState(ES_CONTINUOUS);
        IsEnabled = false;
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Dispose() => Disable();

    private static void PressF15()
    {
        var inputs = new[]
        {
            KeyInput(VK_F15, 0),
            KeyInput(VK_F15, KEYEVENTF_KEYUP),
        };
        SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<INPUT>());
    }

    private static INPUT KeyInput(ushort vk, uint flags) => new()
    {
        type = INPUT_KEYBOARD,
        U = new InputUnion { ki = new KEYBDINPUT { wVk = vk, dwFlags = flags } },
    };

    // ---- Win32 interop ----

    private const uint ES_CONTINUOUS = 0x80000000;
    private const uint ES_SYSTEM_REQUIRED = 0x00000001;
    private const uint ES_DISPLAY_REQUIRED = 0x00000002;
    private const uint INPUT_KEYBOARD = 1;
    private const uint KEYEVENTF_KEYUP = 0x0002;
    private const ushort VK_F15 = 0x7E;

    [DllImport("kernel32.dll")]
    private static extern uint SetThreadExecutionState(uint esFlags);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

    [StructLayout(LayoutKind.Sequential)]
    private struct INPUT
    {
        public uint type;
        public InputUnion U;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct InputUnion
    {
        [FieldOffset(0)] public MOUSEINPUT mi;
        [FieldOffset(0)] public KEYBDINPUT ki;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MOUSEINPUT
    {
        public int dx, dy;
        public uint mouseData, dwFlags, time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KEYBDINPUT
    {
        public ushort wVk, wScan;
        public uint dwFlags, time;
        public IntPtr dwExtraInfo;
    }
}
