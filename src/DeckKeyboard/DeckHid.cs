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
        var guid = DeviceClass;
        if (CM_Get_Device_Interface_List_Size(out uint size, ref guid, null, 0) != 0 || size is < 2 or > 100000)
            throw new IOException("HID Deck не найден.");
        var list = new char[size];
        if (CM_Get_Device_Interface_List(ref guid, null, list, size, 0) != 0)
            throw new IOException("Не удалось перечислить устройства HID.");
        foreach (var path in new string(list).Split('\0', StringSplitOptions.RemoveEmptyEntries))
        {
            if (!path.Contains("vid_28de&pid_1205&mi_02", StringComparison.OrdinalIgnoreCase)) continue;
            using var handle = CreateFile(path, 0x80000000, 3, IntPtr.Zero, 3, 0x40000000, IntPtr.Zero);
            if (handle.IsInvalid) continue;
            using var stream = new FileStream(handle, FileAccess.Read, 1, isAsync: true);
            var buffer = new byte[65];
            int previous = -1;
            using var initialDeadline = CancellationTokenSource.CreateLinkedTokenSource(stop);
            initialDeadline.CancelAfter(TimeSpan.FromSeconds(3));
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
            return;
        }
        throw new IOException("Не удалось открыть встроенный контроллер Deck для чтения.");
    }

    [DllImport("cfgmgr32.dll", EntryPoint = "CM_Get_Device_Interface_List_SizeW", CharSet = CharSet.Unicode)]
    static extern uint CM_Get_Device_Interface_List_Size(out uint length, ref Guid guid, string? id, uint flags);
    [DllImport("cfgmgr32.dll", EntryPoint = "CM_Get_Device_Interface_ListW", CharSet = CharSet.Unicode)]
    static extern uint CM_Get_Device_Interface_List(ref Guid guid, string? id, [Out] char[] buffer, uint length, uint flags);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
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
