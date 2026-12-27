using System;
using System.Buffers.Binary;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32.SafeHandles;

namespace DeckKeyboard;



internal sealed class Haptics
{
    static readonly Guid HidGuid = new("4D1E55B2-F16F-11CF-88CB-001111000030");
    int busy, generation, stopped;
    long next;

    internal void Cancel() => Interlocked.Increment(ref generation);
    internal void Shutdown() { Volatile.Write(ref stopped, 1); Cancel(); }

    internal void Pulse(Settings settings, bool strong = false, bool test = false,
                        Action<string>? result = null, HapticSide? side = null, bool navigation = false)
    {
        if (Volatile.Read(ref stopped) != 0 || (!settings.HapticsEnabled && !test)) return;
        if (settings.HapticsIntensity <= 0) { result?.Invoke("Интенсивность равна нулю."); return; }
        if (Environment.TickCount64 < Interlocked.Read(ref next) || Interlocked.Exchange(ref busy, 1) != 0)
        { result?.Invoke("Подождите и повторите проверку."); return; }
        int duration = Math.Clamp(settings.HapticsDuration, 5, 80);
        int level = Math.Clamp(settings.HapticsIntensity, 1, 100);
        if (strong && settings.HapticsStrong) level = Math.Min(100, level * 3 / 2);
        if (navigation) { duration = Math.Max(5, duration / 2); level = Math.Max(1, level / 2); }
        var actuator = side ?? settings.HapticsSide;
        int ticket = Volatile.Read(ref generation);
        _ = Task.Run(() =>
        {
            int cooldown = Math.Max(30, duration);
            try
            {
                if (ticket != Volatile.Read(ref generation)) return;
                string message = Transmit(actuator, level, duration, () => ticket == Volatile.Read(ref generation));
                if (message != Accepted) cooldown = 750;
                result?.Invoke(message);
            }
            finally
            {
                Interlocked.Exchange(ref next, Environment.TickCount64 + cooldown);
                Volatile.Write(ref busy, 0);
            }
        });
    }

    const string Accepted = "Драйвер принял команду. Ощущение импульса нужно подтвердить вручную.";
    internal static string Transmit(HapticSide side, int intensity, int duration, Func<bool>? allowed = null)
    {
        bool steam = DeckHid.SteamRunning();
        using var device = DeckHid.Open(write: true, out int error);
        if (device == null) return $"HID недоступен (Win32: {error}). Возможно, интерфейс занят.";
        if (allowed?.Invoke() == false) return "Импульс отменён.";
        foreach (var report in steam ? ClickReports(side, intensity) : [MakeReport(side, intensity, duration)])
        {
            if (allowed?.Invoke() == false) return "Импульс отменён.";
            if (!HidD_SetFeature(device, report, report.Length))
                return $"Драйвер отклонил команду HID (Win32: {Marshal.GetLastWin32Error()}).";
        }
        return Accepted;
    }

    internal static string Probe()
    {
        bool steam = DeckHid.SteamRunning();
        using var device = DeckHid.Open(write: true, out int error);
        return device == null ? $"HID недоступен (Win32: {error})." : steam ? "HID доступен. Со Steam используется короткий щелчок фиксированной длины. Проверьте каждый привод." : "HID доступен. Проверьте каждый привод отдельно.";
    }

    internal static byte[] MakeReport(HapticSide side, int intensity, int duration)
    {
        // Legacy Deck trackpad pulse, referenced against Linux hid-steam and SDL
        // controller headers. Zero is the Windows unnumbered report ID.
        int us = Math.Clamp(duration, 5, 80) * 1000;
        ushort count = (ushort)(us > 65000 ? 2 : 1);
        var report = new byte[65];
        report[1] = 0x8F;
        report[2] = 8;
        report[3] = side switch { HapticSide.Left => 1, HapticSide.Right => 0, _ => 2 };
        BinaryPrimitives.WriteUInt16LittleEndian(report.AsSpan(4), (ushort)(us / count));
        BinaryPrimitives.WriteUInt16LittleEndian(report.AsSpan(8), count);
        report[10] = unchecked((byte)(sbyte)(-12 + 18 * Math.Clamp(intensity, 1, 100) / 100));
        return report;
    }

    internal static System.Collections.Generic.IEnumerable<byte[]> ClickReports(HapticSide side, int intensity)
    {
        int stamp = Interlocked.Increment(ref clickSequence);
        if (side is HapticSide.Left or HapticSide.Both) yield return ClickReport(0, intensity, stamp);
        if (side is HapticSide.Right or HapticSide.Both) yield return ClickReport(1, intensity, stamp);
    }

    static int clickSequence = Environment.TickCount;

    static byte[] ClickReport(byte side, int intensity, int stamp)
    {
        // The Deck click variant uses selector 0/1 and a firmware-defined waveform.
        var report = new byte[65];
        report[1] = 0xEA;
        report[2] = 13;
        report[3] = side;
        report[4] = intensity >= 50 ? (byte)2 : (byte)1;
        report[6] = unchecked((byte)(sbyte)(-7 + 12 * Math.Clamp(intensity, 1, 100) / 100));
        report[7] = 4;
        BinaryPrimitives.WriteInt32LittleEndian(report.AsSpan(9), stamp);
        BinaryPrimitives.WriteInt32LittleEndian(report.AsSpan(13), stamp);
        return report;
    }
    [DllImport("hid.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.U1)]
    static extern bool HidD_SetFeature(SafeFileHandle device, byte[] report, int length);
}
