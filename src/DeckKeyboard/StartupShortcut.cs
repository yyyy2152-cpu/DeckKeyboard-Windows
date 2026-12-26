using System;
using System.IO;
using System.Runtime.InteropServices;

namespace DeckKeyboard;

internal static class StartupShortcut
{
    internal static string PathName => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.Startup), "Deck Keyboard.lnk");

    internal static bool Enabled
    {
        get
        {
            if (!File.Exists(PathName)) return false;
            return WithShortcut(PathName, link =>
                string.Equals((string)link.TargetPath, Environment.ProcessPath, StringComparison.OrdinalIgnoreCase)
                && (string)link.Arguments == "--startup");
        }
    }

    internal static void SetEnabled(bool enabled)
    {
        if (enabled)
            Write(PathName, "--startup");
        else if (Enabled)
            File.Delete(PathName);
    }

    internal static void Write(string path, string arguments)
    {
        string exe = Environment.ProcessPath ?? throw new InvalidOperationException("Не найден путь программы.");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        WithShortcut(path, link =>
        {
            link.TargetPath = exe;
            link.Arguments = arguments;
            link.WorkingDirectory = Path.GetDirectoryName(exe);
            link.IconLocation = $"{exe},0";
            link.Description = "Deck Keyboard 3.0.0-beta";
            link.Save();
            return true;
        });
    }

    static bool WithShortcut(string path, Func<dynamic, bool> action)
    {
        var type = Type.GetTypeFromProgID("WScript.Shell", throwOnError: true)!;
        dynamic shell = Activator.CreateInstance(type)!;
        try
        {
            dynamic link = shell.CreateShortcut(path);
            try { return action(link); }
            finally { Marshal.ReleaseComObject(link); }
        }
        finally { Marshal.ReleaseComObject(shell); }
    }
}
