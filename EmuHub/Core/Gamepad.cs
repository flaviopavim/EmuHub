using System.Runtime.InteropServices;
using Avalonia.Threading;

namespace EmuHub.Core;

public enum NavAction { Up, Down, Left, Right, Accept, Back, Menu, PageUp, PageDown }

/// <summary>
/// Reads XInput controllers (Xbox Series, Xbox One, 360 and any controller in XInput mode,
/// incl. PS4/PS5/Switch Pro through Steam Input or DS4Windows) and turns them into navigation actions.
/// </summary>
public sealed class Gamepad : IDisposable
{
    [StructLayout(LayoutKind.Sequential)]
    struct XState { public uint Packet; public ushort Buttons; public byte LT, RT; public short LX, LY, RX, RY; }

    [DllImport("xinput1_4.dll", EntryPoint = "XInputGetState")]
    static extern uint XInputGetState(uint index, out XState state);

    const ushort Up = 0x1, Down = 0x2, Left = 0x4, Right = 0x8, Start = 0x10, Select = 0x20, LB = 0x100, RB = 0x200,
        A = 0x1000, B = 0x2000, Y = 0x8000;
    const int Dead = 16000;
    const int QuitHoldMs = 1000;
    long _quitSince;
    bool _quitSent;

    readonly DispatcherTimer _timer;
    readonly Dictionary<NavAction, long> _nextRepeat = new();
    readonly HashSet<NavAction> _held = new();
    bool _enabled = true, _resync = true, _broken;

    public event Action<NavAction>? Action;
    public int Connected { get; private set; }
    public event Action<int>? ConnectedChanged;
    /// <summary>Start+Select held on any controller while navigation is disabled (a game is running).</summary>
    public event Action? QuitRequested;

    public bool Enabled
    {
        get => _enabled;
        set { _enabled = value; if (value) _resync = true; }
    }

    public Gamepad()
    {
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
        _timer.Tick += (_, _) => Poll();
        _timer.Start();
    }

    void Poll()
    {
        if (_broken) return;

        var pressed = new HashSet<NavAction>();
        int connected = 0;
        bool quit = false;
        try
        {
            for (uint i = 0; i < 4; i++)
            {
                if (XInputGetState(i, out var s) != 0) continue;
                connected++;
                var b = s.Buttons;
                quit |= (b & (Start | Select)) == (Start | Select);
                if ((b & Up) != 0 || s.LY > Dead) pressed.Add(NavAction.Up);
                if ((b & Down) != 0 || s.LY < -Dead) pressed.Add(NavAction.Down);
                if ((b & Left) != 0 || s.LX < -Dead) pressed.Add(NavAction.Left);
                if ((b & Right) != 0 || s.LX > Dead) pressed.Add(NavAction.Right);
                if ((b & A) != 0) pressed.Add(NavAction.Accept);
                if ((b & B) != 0) pressed.Add(NavAction.Back);
                if ((b & (Start | Y)) != 0) pressed.Add(NavAction.Menu);
                if ((b & LB) != 0) pressed.Add(NavAction.PageUp);
                if ((b & RB) != 0) pressed.Add(NavAction.PageDown);
            }
        }
        catch (DllNotFoundException) { _broken = true; return; }
        catch (EntryPointNotFoundException) { _broken = true; return; }

        if (connected != Connected)
        {
            Connected = connected;
            ConnectedChanged?.Invoke(connected);
        }

        if (!_enabled)
        {
            _held.Clear();
            CheckQuit(quit);
            return;
        }

        // After returning from a game, buttons that are already held do nothing until released.
        if (_resync)
        {
            _held.Clear();
            foreach (var p in pressed) _held.Add(p);
            _resync = false;
            return;
        }

        long now = Environment.TickCount64;
        foreach (var a in Enum.GetValues<NavAction>())
        {
            bool down = pressed.Contains(a);
            bool was = _held.Contains(a);
            bool repeatable = a is NavAction.Up or NavAction.Down or NavAction.Left or NavAction.Right
                or NavAction.PageUp or NavAction.PageDown;

            if (down && !was)
            {
                _held.Add(a);
                _nextRepeat[a] = now + 380;
                Action?.Invoke(a);
            }
            else if (down && repeatable && now >= _nextRepeat[a])
            {
                _nextRepeat[a] = now + 85;
                Action?.Invoke(a);
            }
            else if (!down && was)
            {
                _held.Remove(a);
            }
        }
    }

    // fires once per press, only after the buttons were held for a while (games use Start+Select too)
    void CheckQuit(bool held)
    {
        if (!held) { _quitSince = 0; _quitSent = false; return; }
        long now = Environment.TickCount64;
        if (_quitSince == 0) _quitSince = now;
        else if (!_quitSent && now - _quitSince >= QuitHoldMs)
        {
            _quitSent = true;
            QuitRequested?.Invoke();
        }
    }

    public void Dispose() => _timer.Stop();
}
