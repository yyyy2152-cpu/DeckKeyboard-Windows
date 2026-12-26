using System;
using System.Drawing;
using System.IO;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Forms = System.Windows.Forms;

namespace DeckKeyboard;

public sealed class App : System.Windows.Application
{
    Mutex? mutex;
    Forms.NotifyIcon? tray;
    Icon? brand;
    EventWaitHandle? openRequest;
    RegisteredWaitHandle? openWait;

    [STAThread]
    public static int Main(string[] args)
    {
        if (args.Length == 2 && args[0] == "--verify-native")
            return VerifyNative(args[1]);
        if (args.Length == 2 && args[0] == "--hid-probe")
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(40));
            try
            {
                DeckHid.Read(timeout.Token, b => File.AppendAllText(args[1],
                    $"{DateTime.Now:HH:mm:ss} buttons={b:X}\n")).GetAwaiter().GetResult();
            }
            catch (OperationCanceledException) when (timeout.IsCancellationRequested) { }
            catch (Exception e) { File.AppendAllText(args[1], e.Message + "\n"); return 1; }
            return 0;
        }
        if (args.SequenceEqual(new[] { "--remove-own-startup" }))
        {
            StartupShortcut.SetEnabled(false);
            return 0;
        }
        if (args.Length == 2 && args[0] == "--render")
        {
            RenderLayouts(args[1]);
            return 0;
        }
        if (args.Length == 2 && args[0] == "--verify-themes") { VerifyThemes(args[1]); return 0; }
        if (args.Length == 2 && args[0] == "--verify-haptics")
        {
            var report = Haptics.MakeReport(35, 20);
            var extreme = Haptics.MakeReport(100, 999);
            if (report.Length != 65 || report[1] != 234 || report[2] != 19 || report[9] != 20 || extreme[9] != 80) return 1;
            var keyboard = new MainWindow();
            var dialog = new HapticsWindow(keyboard);
            RenderSettings(dialog, args[1]);
            dialog.Close();
            keyboard.Close();

            File.WriteAllText(Path.Combine(args[1], "hid-probe.txt"), Haptics.Probe());
            return 0;
        }
        if (args.Length == 2 && args[0] == "--verify") return Verify(args[1]);
        if (args.Length == 2 && args[0] == "--restart-after" && int.TryParse(args[1], out int pid))
        {
            try
            {
                using var previous = Process.GetProcessById(pid);
                if (!previous.WaitForExit(10000)) return 1;
            }
            catch (ArgumentException) { }
            args = ["--startup"];
        }
        var app = new App { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.Startup += (_, _) => app.Start(args);
        return app.Run();
    }

    void Start(string[] args)
    {
        mutex = new Mutex(true, "DeckKeyboard.SingleInstance", out bool created);
        if (!created)
        {
            if (args.Contains("--show") && EventWaitHandle.TryOpenExisting("DeckKeyboard.Open", out var request))
            {
                using (request) request.Set();
            }
            Shutdown();
            return;
        }
        openRequest = new EventWaitHandle(false, EventResetMode.AutoReset, "DeckKeyboard.Open");
        var keyboard = new MainWindow();
        MainWindow = keyboard;
        keyboard.Initialize();
        openWait = ThreadPool.RegisterWaitForSingleObject(openRequest, (_, _) =>
            Dispatcher.BeginInvoke(() => keyboard.OpenFromTray()), null, Timeout.Infinite, false);
        using var iconStream = typeof(App).Assembly.GetManifestResourceStream("DeckKeyboard.DeckKeyboard.ico")!;
        brand = new Icon(iconStream, 16, 16);
        tray = new Forms.NotifyIcon { Icon = brand, Visible = true, Text = "Deck Keyboard 3.0.0-beta" };
        var menu = new Forms.ContextMenuStrip();
        void Open() => Dispatcher.BeginInvoke(() => keyboard.OpenFromTray(),
            System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        menu.Items.Add("Открыть клавиатуру", null, (_, _) => Open());
        var startup = new Forms.ToolStripMenuItem("Автозапуск с Windows");
        menu.Items.Add(startup);
        menu.Opening += (_, _) =>
        {
            try { startup.Checked = StartupShortcut.Enabled; startup.Enabled = true; }
            catch { startup.Enabled = false; }
        };
        startup.Click += (_, _) =>
        {
            try
            {
                StartupShortcut.SetEnabled(!StartupShortcut.Enabled);
                startup.Checked = StartupShortcut.Enabled;
            }
            catch (Exception e) { MessageBox.Show(e.Message, "Автозапуск Deck Keyboard"); }
        };
        menu.Items.Add("Перезапустить программу", null, (_, _) =>
        {
            try
            {
                var info = new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = false };
                info.ArgumentList.Add("--restart-after");
                info.ArgumentList.Add(Environment.ProcessId.ToString());
                using var successor = Process.Start(info) ?? throw new InvalidOperationException("Не удалось запустить новый процесс.");
                Shutdown();
            }
            catch (Exception e) { MessageBox.Show(e.Message, "Перезапуск Deck Keyboard"); }
        });
        menu.Items.Add("О программе", null, (_, _) =>
            MessageBox.Show("Deck Keyboard 3.0.0-beta\nЭкранная клавиатура для Windows\n\nГорячая клавиша: " +
                            SettingsStore.Load().Hotkey, "О программе"));
        menu.Items.Add("Темы клавиатуры…", null, (_, _) => new ThemeWindow(keyboard).ShowDialog());
        menu.Items.Add("Тактильная отдача…", null, (_, _) => new HapticsWindow(keyboard).ShowDialog());
        menu.Items.Add("Физические кнопки…", null, (_, _) => keyboard.ShowHidSettings());
        menu.Items.Add("Настройки", null, (_, _) => keyboard.ShowSettings());
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("Выход", null, (_, _) => Shutdown());
        tray.ContextMenuStrip = menu;
        tray.DoubleClick += (_, _) => Open();
        if (!args.Contains("--startup"))
        {
            if (args.Contains("--settings")) keyboard.ShowSettings();
            else if (args.Contains("--show") || !SettingsStore.Load().StartHidden) keyboard.ToggleKeyboard();
        }
    }

    static int VerifyNative(string path)
    {
        var gate = new DeckChord();
        int chord = DeckHid.DefaultChord;
        int count = 0;
        foreach (int mask in new[] { chord, 0, DeckHid.L5, chord, chord, DeckHid.L5, chord, 0, chord, chord })
            if (gate.Update(mask, chord)) count++;
        if (count != 2) return 1;
        File.WriteAllText(path, "PASS chord: startup held, duplicate packets and partial release ignored\n");
        var app = new System.Windows.Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        var settings = new HidSettingsWindow();
        settings.Measure(new System.Windows.Size(500, 500));
        settings.Close();
        var keyboard = new MainWindow { VerifyNativeMode = true };
        int toggles = 0;
        var timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMinutes(3) };
        timer.Tick += (_, _) => { timer.Stop(); keyboard.Close(); app.Shutdown(); };
        keyboard.NativeToggle += () =>
        {
            toggles++;
            File.AppendAllText(path, $"{DateTime.Now:HH:mm:ss} Native toggle {toggles}: {(keyboard.IsVisible && toggles % 2 == 1 ? "open" : "hide")}\n");
        };
        app.Startup += (_, _) =>
        {
            app.MainWindow = keyboard;
            keyboard.Initialize();
            timer.Start();
            File.AppendAllText(path, "READY\n");
        };
        return app.Run();
    }
    static int Verify(string output)
    {
        var app = new System.Windows.Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        var editor = new System.Windows.Controls.TextBox();
        var host = new Window { Title = "Deck Keyboard Test — Input", Width = 480, Height = 200, Content = editor };
        var keyboard = new MainWindow();
        var timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        var lines = new System.Collections.Generic.List<string>();
        int step = 0;
        string expectedSymbols = "";
        void TypePage(KeySpec[][] page)
        {
            foreach (var spec in page.SelectMany(row => row).Where(k => k.Id.StartsWith("SYMBOL:")))
            {
                keyboard.VerifyKey(spec.Id);
                expectedSymbols += spec.En;
            }
        }
        var originalClipboard = System.Windows.Clipboard.GetDataObject();
        app.Startup += (_, _) => { host.Show(); editor.Focus(); keyboard.Initialize(); timer.Start(); };
        timer.Tick += (_, _) =>
        {
            try
            {
                step++;
                if (step == 1)
                {
                    host.Activate();
                    editor.Focus();
                    editor.Clear();
                    keyboard.SetPreviewLanguage(false);
                    keyboard.SetVerificationTarget(new System.Windows.Interop.WindowInteropHelper(host).Handle);
                    if (SettingsStore.Load().Hotkey != "Ctrl+Alt+K" || !Native.VerifyHotkey())
                        throw new InvalidOperationException("Cannot send test hotkey.");
                }
                else if (step == 2)
                {
                    lines.Add((keyboard.IsVisible ? "PASS" : "FAIL") + " Ctrl+Alt+K opens");
                    editor.Clear();
                    keyboard.VerifyKey("qQ"); keyboard.VerifyKey("SHIFT"); keyboard.VerifyKey("wW");
                    keyboard.VerifyKey("CAPS"); keyboard.VerifyKey("eE"); keyboard.VerifyKey("CAPS");
                    keyboard.VerifyKey("LANG"); keyboard.VerifyKey("qQ");
                    keyboard.VerifyKey("SHIFT"); keyboard.VerifyKey("3"); keyboard.VerifyKey("1");
                }
                else if (step == 3)
                {
                    lines.Add((editor.Text == "qWEй№1" ? "PASS" : "FAIL") + " RU/EN, Caps, Shift, digit, symbol; text=" + editor.Text);
                    keyboard.VerifyKey("CTRL"); keyboard.VerifyKey("aA");
                    keyboard.VerifyKey("CTRL"); keyboard.VerifyKey("cC");
                    keyboard.VerifyKey("CTRL"); keyboard.VerifyKey("xX");
                    keyboard.VerifyKey("CTRL"); keyboard.VerifyKey("vV");
                    keyboard.VerifyKey("BACK");
                }
                else if (step == 4)
                {
                    lines.Add((editor.Text == "qWEй№" ? "PASS" : "FAIL") + " Ctrl+A/C/X/V and Backspace; text=" + editor.Text);
                    lines.Add((editor.IsKeyboardFocused ? "PASS" : "FAIL") + " editor focus");
                    editor.Clear();
                    keyboard.VerifyKey("NUMBERS");
                    TypePage(Layout.Numbers);
                    keyboard.VerifyKey("MORE");
                    TypePage(Layout.Extended);
                    keyboard.VerifyKey("MORE");
                    keyboard.VerifyKey("SYMBOL:1");
                    expectedSymbols += "1";
                    keyboard.VerifyKey("LETTERS");
                    keyboard.VerifyKey("qQ");
                    expectedSymbols += "й";
                    keyboard.VerifyKey("LANG");
                    keyboard.VerifyKey("NUMBERS");
                    keyboard.VerifyKey("MORE");
                    keyboard.VerifyKey("LETTERS");
                    keyboard.VerifyKey("qQ");
                    expectedSymbols += "q";
                }
                else if (step == 5)
                {
                    lines.Add((editor.Text == expectedSymbols ? "PASS" : "FAIL") +
                              $" all {expectedSymbols.Length - 3} displayed symbols, page navigation and RU/EN retention");
                    lines.Add((editor.IsKeyboardFocused ? "PASS" : "FAIL") + " focus after switching pages");
                    Native.VerifyHotkey();
                }
                else if (step == 6)
                {
                    lines.Add((!keyboard.IsVisible ? "PASS" : "FAIL") + " Ctrl+Alt+K hides");
                    Native.VerifyHotkey();
                }
                else
                {
                    lines.Add((keyboard.IsVisible ? "PASS" : "FAIL") + " Ctrl+Alt+K reopens");
                    if (originalClipboard != null) System.Windows.Clipboard.SetDataObject(originalClipboard, true);
                    else System.Windows.Clipboard.Clear();
                    timer.Stop();
                    File.WriteAllLines(output, lines);
                    app.Shutdown(lines.All(line => line.StartsWith("PASS")) ? 0 : 1);
                }
            }
            catch (Exception e)
            {
                timer.Stop();
                File.WriteAllText(output, e.ToString());
                app.Shutdown(1);
            }
        };
        return app.Run();
    }
    static void VerifyThemes(string output)
    {
        Directory.CreateDirectory(output);
        var lines = new System.Collections.Generic.List<string>();
        var draft = KeyboardTheme.BuiltIns[0] with { Name = "Тест JSON", Glow = .65, Radius = 9 };
        string path = Path.Combine(output, "example.json");
        ThemeStore.Export(path, draft);
        var imported = ThemeStore.Import(path);
        if (imported.Name != draft.Name || imported.Glow != draft.Glow || !imported.Accents!.SequenceEqual(draft.Accents!))
            throw new InvalidOperationException("JSON round trip failed.");
        try { KeyboardTheme.Validate(draft with { Background = "invalid" }); throw new InvalidOperationException("Invalid color accepted."); }
        catch (InvalidDataException) { }
        var statePath = Path.Combine(output, "test-config.json");
        ThemeStore.SaveTo(statePath, new ThemeConfig { Active = imported.Name, Custom = [imported] });
        var saved = ThemeStore.LoadFrom(statePath);
        if (saved.Current.Name != imported.Name) throw new InvalidOperationException("Active theme was not restored.");
        var renamed = imported with { Name = "После переименования" };
        ThemeStore.SaveTo(statePath, saved with { Active = renamed.Name, Custom = [renamed] });
        if (ThemeStore.LoadFrom(statePath).Current.Name != renamed.Name) throw new InvalidOperationException("Rename was not restored.");
        ThemeStore.SaveTo(statePath, saved with { Active = "Candy", Custom = [] });
        if (ThemeStore.LoadFrom(statePath).Current.Name != "Candy") throw new InvalidOperationException("Deletion fallback failed.");
        lines.Add("PASS JSON export/import, validation, active theme persistence, rename and deletion fallback");
        foreach (var theme in KeyboardTheme.BuiltIns)
        {
            KeyboardTheme.Validate(theme);
            RenderLayouts(Path.Combine(output, theme.Name), theme);
            RenderLayouts(Path.Combine(output, theme.Name, "Numbers"), theme, 1);
            RenderLayouts(Path.Combine(output, theme.Name, "Extended"), theme, 2);
            lines.Add($"PASS WPF render and key bounds, RU/EN and both symbol pages: {theme.Name}");
        }
        var keyboard = new MainWindow();
        var editor = new ThemeWindow(keyboard);
        editor.Measure(new System.Windows.Size(580, 670));
        lines.Add("PASS theme editor construction and layout");
        editor.Close();
        keyboard.Close();
        File.WriteAllLines(Path.Combine(output, "themes-tests.txt"), lines);
    }

    static void RenderSettings(Window window, string output)
    {
        Directory.CreateDirectory(output);
        var body = (FrameworkElement)window.Content;
        var size = new System.Windows.Size(480, 330);
        window.Content = null;
        var content = new System.Windows.Controls.Border { Child = body, Background = System.Windows.Media.Brushes.White };
        content.Measure(size);
        content.Arrange(new Rect(size));
        content.UpdateLayout();
        var bitmap = new RenderTargetBitmap(480, 330, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(content);
        var png = new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream = File.Create(Path.Combine(output, "haptics-settings.png"));
        png.Save(stream);
    }

    static void RenderLayouts(string output, KeyboardTheme? theme = null, int symbolPage = 0)
    {
        Directory.CreateDirectory(output);
        var keyboard = new MainWindow();
        if (theme != null) keyboard.ApplyTheme(theme);
        if (symbolPage > 0) keyboard.VerifyKey("NUMBERS");
        if (symbolPage > 1) keyboard.VerifyKey("MORE");
        var panel = (FrameworkElement)keyboard.Content;
        foreach (bool russian in new[] { true, false })
        {
            keyboard.SetPreviewLanguage(russian);
            var size = new System.Windows.Size(1272, 300);
            panel.Measure(size);
            panel.Arrange(new Rect(size));
            panel.UpdateLayout();

            foreach (var cap in Descendants(panel).OfType<Keycap>())
            {
                var rect = cap.TransformToAncestor(panel).TransformBounds(new Rect(cap.RenderSize));
                if (rect.Left < 0 || rect.Top < 0 || rect.Right > size.Width || rect.Bottom > size.Height ||
                    cap.ActualHeight < 28 || cap.ActualWidth < 30)
                    throw new InvalidOperationException($"Key outside layout: {cap.Spec.Id} {rect}");
            }
            var bitmap = new RenderTargetBitmap(1272, 300, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(panel);
            var png = new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(bitmap));
            using var stream = File.Create(Path.Combine(output, russian ? "DeckKeyboard-RU.png" : "DeckKeyboard-EN.png"));
            png.Save(stream);
        }
        if (Layout.Rows.SelectMany(row => row).Count(k => k.Symbol(true, false, false) is char c && c >= 'а' && c <= 'я' || k.Ru == "ёЁ") != 33)
            throw new InvalidOperationException("Incomplete Cyrillic alphabet.");
        if (Layout.Rows.SelectMany(row => row).Count(k => k.Symbol(false, false, false) is char c && c >= 'a' && c <= 'z') != 26)
            throw new InvalidOperationException("Incomplete Latin alphabet.");
        var letter = Layout.Rows[1][1];
        if (letter.Symbol(true, false, true) != 'Й' || letter.Symbol(false, true, true) != 'q' ||
            Layout.Rows[0][4].Symbol(true, true, true) != '№')
            throw new InvalidOperationException("Unexpected Shift/Caps mapping.");
        keyboard.Close();
    }

    static System.Collections.Generic.IEnumerable<DependencyObject> Descendants(DependencyObject root)
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            yield return child;
            foreach (var descendant in Descendants(child)) yield return descendant;
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        openWait?.Unregister(null);
        openRequest?.Dispose();
        tray?.ContextMenuStrip?.Dispose();
        tray?.Dispose();
        brand?.Dispose();
        mutex?.Dispose();
        base.OnExit(e);
    }
}
