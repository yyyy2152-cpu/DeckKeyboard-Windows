using System;
using System.Buffers.Binary;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32.SafeHandles;

namespace DeckKeyboard;

internal sealed class Haptics
{
    static readonly Guid HidGuid = new("4D1E55B2-F16F-11CF-88CB-001111000030");
    int busy;
    int generation;
    long next;

    internal void Cancel() => Interlocked.Increment(ref generation);
    internal void Pulse(Settings settings, bool strong = false, bool test = false, Action<string>? result = null)
    {
        if ((!settings.HapticsEnabled && !test) || settings.HapticsIntensity <= 0)
        { result?.Invoke("Интенсивность вибрации равна нулю."); return; }
        if ((!test && Environment.TickCount64 < Interlocked.Read(ref next)) || Interlocked.Exchange(ref busy, 1) != 0)
        { result?.Invoke("Подождите и повторите проверку."); return; }
        int duration = Math.Clamp(settings.HapticsDuration, 5, 80);
        int level = Math.Clamp(settings.HapticsIntensity, 1, 100);
        int ticket = Volatile.Read(ref generation);
        if (strong && settings.HapticsStrong) level = Math.Min(100, (int)Math.Ceiling(level * 1.5));
        _ = Task.Run(() =>
        {
            try
            {
                if (ticket != Volatile.Read(ref generation)) return;
                using var device = Open(settings.UseNativeHid && !DeckHid.SteamRunning());
                if (device == null)
                {
                    if (!test) Interlocked.Exchange(ref next, Environment.TickCount64 + 750);
                    result?.Invoke(Unavailable); return;
                }
                if (ticket != Volatile.Read(ref generation)) return;
                byte[] report = MakeReport(level, duration);
                bool accepted = HidD_SetFeature(device, report, report.Length);
                Interlocked.Exchange(ref next, Environment.TickCount64 + Math.Max(30, duration));
                result?.Invoke(accepted ? "Команда отправлена. Проверьте, почувствовали ли вы импульс." : Unavailable);
            }
            finally { Volatile.Write(ref busy, 0); }
        });
    }

    internal static string Probe(bool native = false)
    {
        using var device = Open(native && !DeckHid.SteamRunning());
        return device == null ? Unavailable : "Интерфейс Deck доступен. Нажмите «Проверить вибрацию».";
    }

    const string Unavailable = "Отдача недоступна: встроенный HID занят или отсутствует. Закройте Steam и другие программы контроллера и повторите проверку.";

    internal static byte[] MakeReport(int intensity, int duration)
    {
        // Steam Deck feature report 0xEA: finite tone on the right actuator.
        // Leave the firmware gain limit and controller mappings untouched.
        var report = new byte[65];
        report[1] = 0xEA;
        report[2] = 19;
        report[3] = 2;
        report[4] = 3;
        report[5] = 0;
        report[6] = unchecked((byte)(sbyte)Math.Round(-24 + 24 * Math.Clamp(intensity, 1, 100) / 100d));
        BinaryPrimitives.WriteUInt16LittleEndian(report.AsSpan(7), 160);
        BinaryPrimitives.WriteInt16LittleEndian(report.AsSpan(9), (short)Math.Clamp(duration, 5, 80));
        return report;
    }

    static SafeFileHandle? Open(bool share)
    {
        var guid = HidGuid;
        if (CM_Get_Device_Interface_List_Size(out uint size, ref guid, null, 0) != 0 || size is < 2 or > 100000) return null;
        var buffer = new char[size];
        if (CM_Get_Device_Interface_List(ref guid, null, buffer, size, 0) != 0) return null;
        foreach (var path in new string(buffer).Split('\0', StringSplitOptions.RemoveEmptyEntries)
            .Where(s => s.Contains("vid_28de&pid_1205&mi_02", StringComparison.OrdinalIgnoreCase)))
        {
            // Exclusive, short-lived handle. If another client holds it, skip haptics.
            var handle = CreateFile(path, 0xC0000000, share ? 3u : 0u, IntPtr.Zero, 3, 0, IntPtr.Zero);
            if (!handle.IsInvalid) return handle;
            handle.Dispose();
        }
        return null;
    }

    [DllImport("cfgmgr32.dll", EntryPoint = "CM_Get_Device_Interface_List_SizeW", CharSet = CharSet.Unicode)]
    static extern uint CM_Get_Device_Interface_List_Size(out uint length, ref Guid guid, string? id, uint flags);
    [DllImport("cfgmgr32.dll", EntryPoint = "CM_Get_Device_Interface_ListW", CharSet = CharSet.Unicode)]
    static extern uint CM_Get_Device_Interface_List(ref Guid guid, string? id, [Out] char[] buffer, uint length, uint flags);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    static extern SafeFileHandle CreateFile(string path, uint access, uint share, IntPtr security, uint mode, uint flags, IntPtr template);
    [DllImport("hid.dll")]
    [return: MarshalAs(UnmanagedType.U1)]
    static extern bool HidD_SetFeature(SafeFileHandle device, byte[] report, int length);
}
