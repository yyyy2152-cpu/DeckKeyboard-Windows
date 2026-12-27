using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Threading;
using Drawing = System.Drawing;
using Forms = System.Windows.Forms;

namespace DeckKeyboard;

internal static class ReleaseCapture
{
    internal static int Run(string output)
    {
        UiLanguage.English = true;
        var monitor = Forms.Screen.PrimaryScreen?.Bounds ?? default;
        if (monitor.Width != 1280 || monitor.Height != 800) return 2;
        Directory.CreateDirectory(output);
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        var keyboard = new MainWindow();
        keyboard.UseCaptureSettings(false);
        var window = new ControlCenter(keyboard, () => { }, capture: true)
        { WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, Topmost = true };
        int dpi = (int)GetDpiForSystem();
        double scale = dpi / 96d;
        window.Width = 1280 / scale;
        window.Height = 800 / scale;
        window.Left = window.Top = 0;
        window.WindowStartupLocation = WindowStartupLocation.Manual;

        var field = new TextBox
        {
            FontSize = 34, Background = KeyboardTheme.Brush("#142840"), Foreground = ShellPalette.Ink,
            BorderBrush = ShellPalette.Accent, BorderThickness = new Thickness(2), Padding = new Thickness(16),
            Margin = new Thickness(55, 85, 55, 0), Height = 68, VerticalAlignment = VerticalAlignment.Top
        };
        var editor = new Window
        {
            WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, WindowStartupLocation = WindowStartupLocation.Manual,
            Width = window.Width, Height = window.Height, Left = 0, Top = 0,
            Background = KeyboardTheme.Brush("#0B182A"), Content = field, Title = "Deck Keyboard — input preview"
        };
        var themes = KeyboardTheme.BuiltIns.Where(t => t.Look != GameLook.None).ToArray();
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1000) };
        int step = 0;
        void Save(string name)
        {
            // Capture the real app and overlay on the device. Both windows cover the desktop.
            using var image = new Drawing.Bitmap(monitor.Width, monitor.Height);
            using var graphics = Drawing.Graphics.FromImage(image);
            graphics.CopyFromScreen(monitor.Left, monitor.Top, 0, 0, monitor.Size);
            image.Save(Path.Combine(output, name + ".png"), Drawing.Imaging.ImageFormat.Png);
        }
        timer.Tick += (_, _) =>
        {
            try
            {
                timer.Stop();
                if (step == 0) { Save("home"); window.ShowPage(2); }
                else if (step == 1) { Save("game-themes"); window.ShowPage(4); }
                else if (step == 2) { Save("haptics"); window.ShowPage(5); }
                else if (step == 3)
                {
                    Save("physical-buttons");
                    window.Hide();
                    editor.Show();
                    editor.Activate();
                    field.Focus();
                    keyboard.SetVerificationTarget(new WindowInteropHelper(editor).Handle);
                    keyboard.Initialize();
                    keyboard.ApplyTheme(themes[0]);
                    keyboard.OpenFromTray();
                }
                else if (step < 12)
                {
                    int i = step - 4;
                    Save(themes[i].Name.ToLowerInvariant().Replace(' ', '-'));
                    if (i + 1 < themes.Length) keyboard.ApplyTheme(themes[i + 1]);
                }
                else if (step == 12)
                {
                    keyboard.UseCaptureSettings(true);
                    keyboard.ApplyTheme(KeyboardTheme.BuiltIns[1]);
                    foreach (var action in new[] { "SHIFT", "hH", "eE", "lL", "lL", "oO", ",<", "SPACE",
                        "SHIFT", "sS", "tT", "eE", "aA", "mM", "SPACE", "SHIFT", "dD", "eE", "cC", "kK", "SHIFT", "1" })
                        keyboard.VerifyKey(action);
                }
                else
                {
                    if (field.Text != "Hello, Steam Deck!" || !keyboard.PreviewMatches(field.Text))
                        throw new InvalidOperationException("The preview demonstration did not match the receiving field.");
                    Save("text-preview");
                    timer.Stop();
                    app.Shutdown();
                }
                if (step <= 12) timer.Start();
                step++;
            }
            catch (Exception e)
            {
                File.WriteAllText(Path.Combine(output, "capture-error.txt"), e.GetType().Name + ": " + e.Message);
                timer.Stop();
                app.Shutdown(1);
            }
        };
        app.Startup += (_, _) => { window.Show(); timer.Start(); };
        return app.Run();
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern uint GetDpiForSystem();
}
