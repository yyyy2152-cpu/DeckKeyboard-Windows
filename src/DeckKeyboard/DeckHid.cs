using System;
using System.Buffers.Binary;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32.SafeHandles;

namespace DeckKeyboard;

internal static class DeckHid
{
    internal const int L4 = 1, L5 = 2, R4 = 4, R5 = 8, DefaultChord = L5 | R5 | R4;
    static readonly Guid DeviceClass = new("4D1E55B2-F16F-11CF-88CB-001111000030");

    internal static bool Decode(ReadOnlySpan<byte> report, out int buttons)
    {
        buttons = 0;
        // Windows includes report ID zero for an unnumbered 64-byte Valve report.
        if (report.Length == 65 && report[0] == 0) report = report[1..];
        if (report.Length != 64 || report[0] != 1 || report[1] != 0 || report[2] != 9 || report[3] != 64) return false;
        uint low = BinaryPrimitives.ReadUInt32LittleEndian(report[8..]);
        uint high = BinaryPrimitives.ReadUInt32LittleEndian(report[12..]);
        buttons = ((high & 0x200) != 0 ? L4 : 0) | ((low & 0x8000) != 0 ? L5 : 0)
                | ((high & 0x400) != 0 ? R4 : 0) | ((low & 0x10000) != 0 ? R5 : 0);
        // Map A/B/X/Y and D-pad to the XInput layout used by the panel.
        uint nav = ((low & 0x100) >> 8) | ((low & 0x800) >> 10) | ((low & 0x400) >> 8) | ((low & 0x200) >> 6);
        uint face = ((low & 0x80) << 5) | ((low & 0x20) << 8) | ((low & 0x40) << 8) | ((low & 0x10) << 11);
        buttons |= (int)((nav | face) << 16);
        return true;
    }

    internal static bool SteamRunning()
    {
        var processes = System.Diagnostics.Process.GetProcessesByName("steam");
        try { return processes.Length != 0; }
        finally { foreach (var process in processes) process.Dispose(); }
    }

    internal static async Task Read(CancellationToken stop, Action<int> received)
    {
        using var handle = Open(write: false, out int error);
        if (handle == null) throw new IOException($"Не удалось открыть встроенный HID (Win32: {error}).");
        {
            using var stream = new FileStream(handle, FileAccess.Read, 1, isAsync: true);
            var buffer = new byte[65];
            int previous = -1;

            while (!stop.IsCancellationRequested)
            {
                int count;
                if (previous >= 0)
                    count = await stream.ReadAsync(buffer, stop).ConfigureAwait(false);
                else
                {
                    using var deadline = CancellationTokenSource.CreateLinkedTokenSource(stop);
                    deadline.CancelAfter(TimeSpan.FromSeconds(3));
                    try { count = await stream.ReadAsync(buffer, deadline.Token).ConfigureAwait(false); }
                    catch (OperationCanceledException) when (!stop.IsCancellationRequested)
                    { throw new IOException("Deck не присылает входные отчёты."); }
                }
                if (count == 0) throw new IOException("HID Deck отключён.");
                if (!Decode(buffer.AsSpan(0, count), out int buttons))
                {
                    if (previous < 0) throw new IOException("Неизвестный формат входного отчёта Deck.");
                    continue;
                }
                if (buttons == previous) continue;
                previous = buttons;
                received(buttons);
            }
        }
    }

    // Separate shared handles keep blocking feature writes off the input reader.
    internal static SafeFileHandle? Open(bool write, out int error)
    {
        error = 1167;
        var guid = DeviceClass;
        if (CM_Get_Device_Interface_List_Size(out uint size, ref guid, null, 0) != 0 || size is < 2 or > 100000) return null;
        var list = new char[size];
        if (CM_Get_Device_Interface_List(ref guid, null, list, size, 0) != 0) return null;
        foreach (var path in new string(list).Split('\0', StringSplitOptions.RemoveEmptyEntries))
        {
            if (!path.Contains("vid_28de&pid_1205&mi_02", StringComparison.OrdinalIgnoreCase)) continue;
            var handle = CreateFile(path, write ? 0x40000000u : 0x80000000u, 3, IntPtr.Zero, 3,
                write ? 0u : 0x40000000u, IntPtr.Zero);
            if (!handle.IsInvalid) { error = 0; return handle; }
            error = Marshal.GetLastWin32Error();
            handle.Dispose();
        }
        return null;
    }
    internal static string Describe(SafeFileHandle device)
    {
        if (!HidD_GetPreparsedData(device, out var data)) return "HID capabilities unavailable";
        try
        {
            if (HidP_GetCaps(data, out var caps) != 0x00110000) return "HID capabilities unavailable";
            return $"usage={caps.Page:X4}:{caps.Usage:X4}; input={caps.Input}; output={caps.Output}; feature={caps.Feature}";
        }
        finally { HidD_FreePreparsedData(data); }
    }

    [StructLayout(LayoutKind.Sequential)]
    struct HidCaps
    {
        public ushort Usage, Page, Input, Output, Feature;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 17)] public ushort[] Reserved;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 10)] public ushort[] Counts;
    }
    [DllImport("hid.dll")] [return: MarshalAs(UnmanagedType.U1)]
    static extern bool HidD_GetPreparsedData(SafeFileHandle device, out IntPtr data);
    [DllImport("hid.dll")] static extern int HidP_GetCaps(IntPtr data, out HidCaps caps);
    [DllImport("hid.dll")] [return: MarshalAs(UnmanagedType.U1)]
    static extern bool HidD_FreePreparsedData(IntPtr data);
    [DllImport("cfgmgr32.dll", EntryPoint = "CM_Get_Device_Interface_List_SizeW", CharSet = CharSet.Unicode)]
    static extern uint CM_Get_Device_Interface_List_Size(out uint length, ref Guid guid, string? id, uint flags);
    [DllImport("cfgmgr32.dll", EntryPoint = "CM_Get_Device_Interface_ListW", CharSet = CharSet.Unicode)]
    static extern uint CM_Get_Device_Interface_List(ref Guid guid, string? id, [Out] char[] buffer, uint length, uint flags);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern SafeFileHandle CreateFile(string path, uint access, uint share, IntPtr security, uint mode, uint flags, IntPtr template);
}

internal sealed class DeckChord
{
    bool armed;
    internal void Reset() => armed = false;
    internal bool Update(int pressed, int chord)
    {
        if ((pressed & chord) == 0) { armed = true; return false; }
        if (!armed || (pressed & chord) != chord) return false;
        armed = false;
        return true;
    }
}
