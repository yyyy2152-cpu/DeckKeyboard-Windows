using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Input;

namespace DeckKeyboard;

internal static class Native
{
    [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
    [DllImport("user32.dll")] internal static extern int GetWindowLong(IntPtr hwnd, int index);
    [DllImport("user32.dll")] internal static extern int SetWindowLong(IntPtr hwnd, int index, int value);
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr hwnd, int id, uint modifiers, uint key);
    [DllImport("user32.dll")] internal static extern bool UnregisterHotKey(IntPtr hwnd, int id);
    [DllImport("user32.dll")] static extern uint SendInput(uint count, Input[] input, int size);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")] internal static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);
    [DllImport("user32.dll", CharSet = CharSet.Auto)] internal static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);
    [DllImport("user32.dll")] internal static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int w, int h, uint flags);
    [DllImport("xinput1_4.dll")] static extern uint XInputGetState(uint index, out PadState state);
    [StructLayout(LayoutKind.Sequential)] internal struct Rect { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] internal struct MonitorInfo { public int Size; public Rect Full, Work; public uint Flags; }
    [StructLayout(LayoutKind.Sequential)]
    struct PadState { public uint Packet; public ushort Buttons; public byte LT, RT; public short LX, LY, RX, RY; }
    [StructLayout(LayoutKind.Explicit, Size = 40)]
    struct Input { [FieldOffset(0)] public uint Type; [FieldOffset(8)] public KeyData Key; }
    [StructLayout(LayoutKind.Sequential)]
    struct KeyData { public ushort VK, Scan; public uint Flags, Time; public UIntPtr Extra; }

    internal static bool IsExternal(IntPtr window) =>
        window != IntPtr.Zero && GetWindowThreadProcessId(window, out uint pid) != 0 && pid != Environment.ProcessId;

    internal static bool Bind(IntPtr hwnd, int id, string? spec)
    {
        if (string.IsNullOrWhiteSpace(spec)) return false;
        uint modifiers = 0, key = 0;
        foreach (var part in spec.Split('+', StringSplitOptions.TrimEntries))
        {
            switch (part.ToUpperInvariant())
            {
                case "CTRL": modifiers |= 2; break;
                case "ALT": modifiers |= 1; break;
                case "SHIFT": modifiers |= 4; break;
                case "WIN": modifiers |= 8; break;
                default:
                    if (key != 0 || !Enum.TryParse<Key>(part, true, out var value)) return false;
                    key = (uint)KeyInterop.VirtualKeyFromKey(value);
                    break;
            }
        }
        return modifiers != 0 && key != 0 && RegisterHotKey(hwnd, id, modifiers | 0x4000, key);
    }

    static Input Event(ushort vk, char? symbol = null, bool up = false) => new()
    {
        Type = 1,
        Key = new KeyData
        {
            VK = vk, Scan = symbol ?? '\0',
            Flags = (up ? 2u : 0u) | (symbol.HasValue ? 4u : vk is >= 0x25 and <= 0x28 or 0x2E ? 1u : 0)
        }
    };

    internal static bool Send(ushort vk, char? symbol, bool shift, bool ctrl, bool alt)
    {
        bool unicode = symbol.HasValue && !ctrl && !alt;
        if (!unicode && vk == 0) return false;
        var sequence = new List<Input>();
        foreach (var (enabled, modifier) in new (bool, ushort)[] { (ctrl, 0x11), (alt, 0x12), (shift && !unicode, 0x10) })
            if (enabled && GetAsyncKeyState(modifier) >= 0) sequence.Add(Event(modifier));
        int modifierCount = sequence.Count;
        sequence.Add(unicode ? Event(0, symbol) : Event(vk));
        sequence.Add(unicode ? Event(0, symbol, true) : Event(vk, up: true));
        for (int i = modifierCount - 1; i >= 0; i--) sequence.Add(Event(sequence[i].Key.VK, up: true));
        var input = sequence.ToArray();
        int size = Marshal.SizeOf<Input>();
        uint count = SendInput((uint)input.Length, input, size);
        if (count > 0 && count < input.Length)
        {
            // Recover only key-down events that actually reached the input stream.
            var release = new List<Input>();
            int keyPosition = modifierCount;
            if (count == keyPosition + 1) release.Add(input[keyPosition + 1]);
            for (int i = Math.Min((int)count, modifierCount) - 1; i >= 0; i--)
            {
                int upPosition = input.Length - 1 - i;
                if (count <= upPosition) release.Add(input[upPosition]);
            }
            if (release.Count > 0) SendInput((uint)release.Count, release.ToArray(), size);
        }
        return count == input.Length;
    }

    internal static bool VerifyHotkey() => Send(0x4B, null, false, true, true);
    internal static bool ReadPad(ref uint? index, out ushort buttons, out short x, out short y)
    {
        if (index.HasValue && XInputGetState(index.Value, out var current) == 0)
        { buttons = current.Buttons; x = current.LX; y = current.LY; return true; }
        index = null;
        for (uint slot = 0; slot < 4; slot++)
        {
            if (XInputGetState(slot, out var state) != 0) continue;
            index = slot;
            buttons = state.Buttons; x = state.LX; y = state.LY; return true;
        }
        buttons = 0; x = y = 0;
        return false;
    }
}
