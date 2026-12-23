using System.Diagnostics;
using System.Runtime.InteropServices;

namespace ScTelemetryDeck;

/// <summary>A key by its keyboard scan code, which is what the game reads. Code 0 is the left mouse button.</summary>
public sealed record GameKey(string Name, ushort ScanCode);

/// <summary>Presses keys for the actions the game's API doesn't offer. Every call returns false when it did nothing.</summary>
public interface IGameKeys
{
    bool Down(GameKey key);

    void Up(GameKey key);

    bool Wheel(int clicks);
}

/// <summary>The keys to press. They must match the keyboard bindings in the game; null shows NO KEY.</summary>
public static class GameKeys
{
    public static readonly GameKey
        Primary = new("1", 0x02), Secondary = new("2", 0x03), Sidearm = new("3", 0x04), Medpen = new("4", 0x05),
        MultiTool = new("5", 0x06), Grenade = new("G", 0x22), Reload = new("R", 0x13);

    /// <summary>The game's "Engage Quantum Drive (Hold)". The same button fires the guns outside quantum mode.</summary>
    public static readonly GameKey Jump = new("left mouse", 0);

    public static readonly GameKey? TargetHostile = null;
}

/// <summary>Sends real key presses, and only while Star Citizen is the window in front.</summary>
public sealed class WindowsGameKeys : IGameKeys
{
    private const uint Keyboard = 1, Mouse = 0, KeyUp = 0x0002, ScanCode = 0x0008, MouseWheel = 0x0800, LeftDown = 0x0002, LeftUp = 0x0004;
    private const int WheelStep = 120;

    public bool Down(GameKey key) => GameInFront() && Send(Press(key, up: false));

    // A key that went down must come up, whatever window is in front by then.
    public void Up(GameKey key) => Send(Press(key, up: true));

    public bool Wheel(int clicks) =>
        GameInFront() && Send(new Input { Type = Mouse, Mouse = new() { Data = clicks * WheelStep, Flags = MouseWheel } });

    private static Input Press(GameKey key, bool up) => key.ScanCode == 0
        ? new Input { Type = Mouse, Mouse = new() { Flags = up ? LeftUp : LeftDown } }
        : new Input { Type = Keyboard, Key = new() { Scan = key.ScanCode, Flags = up ? ScanCode | KeyUp : ScanCode } };

    private static bool GameInFront()
    {
        _ = GetWindowThreadProcessId(GetForegroundWindow(), out var id);
        try
        {
            using var process = Process.GetProcessById((int)id);
            return process.ProcessName.Equals("StarCitizen", StringComparison.OrdinalIgnoreCase);
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    private static bool Send(Input input) => SendInput(1, [input], Marshal.SizeOf<Input>()) == 1;

    [DllImport("user32.dll")]
    private static extern nint GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(nint window, out uint processId);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint count, Input[] inputs, int size);

    [StructLayout(LayoutKind.Explicit)]
    internal struct Input
    {
        [FieldOffset(0)] public uint Type;
        [FieldOffset(8)] public MouseInput Mouse;
        [FieldOffset(8)] public KeyInput Key;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct MouseInput
    {
        public int X, Y, Data;
        public uint Flags, Time;
        public nint Extra;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct KeyInput
    {
        public ushort Virtual, Scan;
        public uint Flags, Time;
        public nint Extra;
    }
}
