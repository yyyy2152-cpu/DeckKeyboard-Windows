using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Microsoft.Win32;

namespace DeckKeyboard;

public sealed class MainWindow : Window
{
    const int HotId = 9001;
    readonly DispatcherTimer repeat = new(), pad = new() { Interval = TimeSpan.FromMilliseconds(20) };
    readonly DeckChord nativeChord = new();
    System.Threading.CancellationTokenSource? nativeStop;

    bool nativePadAvailable;
    ushort nativePadButtons;
    internal bool VerifyNativeMode { get; set; }
    internal event Action? NativeToggle;
    enum Page { Letters, Numbers, Extended }
    Page page;
    KeyboardTheme activeTheme = KeyboardTheme.BuiltIns[1];
    readonly InputPreview inputPreview = new();
    readonly DispatcherTimer previewWatch = new() { Interval = TimeSpan.FromMilliseconds(180) };
    DockPanel paletteLayout = null!;
    Grid keyGrid = null!;
    Border palettePanel = null!;
    TextBlock paletteBrand = null!;
    readonly TextBlock status = new() { Foreground = Brushes.White };
    readonly List<List<Keycap>> rows = new();
    HwndSource? source;
    internal Haptics Feedback { get; } = new();
    Settings settings = SettingsStore.Load();
    IntPtr target, verificationTarget;
    Keycap? held;
    bool ru = true, shift, caps, ctrl, alt, opening, closing;
    int row, column;
    uint? padIndex;
    ushort previousPad, direction;
    bool stickX, stickY, padArmed;
    long nextDirection;
    string? registered;
    string? hotkeyError;

    public MainWindow()
    {
        Title = "Deck Keyboard 3.1.0-beta";
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = ShowActivated = false;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        Build();
        previewWatch.Tick += (_, _) => inputPreview.CheckTarget(target);
        ApplyTheme(ThemeStore.Load().Current);
        SourceInitialized += (_, _) =>
        {
            source = HwndSource.FromHwnd(new WindowInteropHelper(this).Handle)!;
            Native.SetWindowLong(source.Handle, -20, Native.GetWindowLong(source.Handle, -20) | 0x08000000);
            source.AddHook(WindowMessage);
            RegisterConfiguredHotkey();
        };
        repeat.Tick += (_, _) =>
        {
            if (held is null || !TargetIsReady()) { CancelPress(); return; }
            repeat.Interval = TimeSpan.FromMilliseconds(65);
            SendKey(held.Spec, feedback: false);
        };
        pad.Tick += (_, _) => PollController();
        SystemEvents.DisplaySettingsChanged += DisplayChanged;
        SystemEvents.PowerModeChanged += PowerChanged;
        Closed += (_, _) =>
        {
            previewWatch.Stop();
            inputPreview.Clear();
            Feedback.Shutdown();
            StopNative();
            SystemEvents.DisplaySettingsChanged -= DisplayChanged;
            SystemEvents.PowerModeChanged -= PowerChanged;
            repeat.Stop(); pad.Stop();
            if (source != null) Native.UnregisterHotKey(source.Handle, HotId);
        };
    }

    public void Initialize()
    {
        new WindowInteropHelper(this).EnsureHandle();
        RestartNative();
    }

    void StopNative()
    {
        var previous = nativeStop;
        nativeStop = null;
        previous?.Cancel();
        nativeChord.Reset();
        nativePadAvailable = false;
        nativePadButtons = 0;
    }

    void RestartNative()
    {
        StopNative();
        if ((!settings.UseNativeHid && !VerifyNativeMode) || verificationTarget != IntPtr.Zero) return;
        int chord = settings.NativeHidChord is >= 1 and <= 15 ? settings.NativeHidChord : DeckHid.DefaultChord;
        var lifetime = nativeStop = new System.Threading.CancellationTokenSource();
        var token = lifetime.Token;
        _ = System.Threading.Tasks.Task.Run(async () =>
        {
            try
            {
                while (!token.IsCancellationRequested)
                {
                    try
                    {
                        if (!DeckHid.SteamRunning())
                        {
                            using var session = System.Threading.CancellationTokenSource.CreateLinkedTokenSource(token);
                            var watch = WaitForSteam(session);
                            try
                            {
                                await DeckHid.Read(session.Token, buttons => Dispatcher.BeginInvoke(() =>
                                {
                                    if (session.IsCancellationRequested || token.IsCancellationRequested) return;
                                    nativePadAvailable = true;
                                    nativePadButtons = (ushort)((uint)buttons >> 16);
                                    if (nativeChord.Update(buttons, chord) && !DeckHid.SteamRunning())
                                    { ToggleKeyboard(); NativeToggle?.Invoke(); }
                                }));
                            }
                            finally
                            {
                                session.Cancel();
                                await watch;
                                _ = Dispatcher.BeginInvoke(() => { if (!token.IsCancellationRequested) { nativeChord.Reset(); nativePadAvailable = false; nativePadButtons = 0; } });
                            }
                        }
                    }
                    catch (System.IO.IOException) { } // Device missing or busy. Keep the Windows hotkey.
                    catch (UnauthorizedAccessException) { }
                    catch (OperationCanceledException) when (!token.IsCancellationRequested) { } // Steam took ownership.
                    await System.Threading.Tasks.Task.Delay(2500, token);
                }
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested) { }
            finally
            {
                await Dispatcher.InvokeAsync(() => { if (nativeStop == lifetime) nativeStop = null; });
                lifetime.Dispose();
            }
        });
    }

    internal static async System.Threading.Tasks.Task WaitForSteam(System.Threading.CancellationTokenSource session)
    {
        try
        {
            while (!session.IsCancellationRequested)
            {
                await System.Threading.Tasks.Task.Delay(2000, session.Token);
                if (DeckHid.SteamRunning()) { session.Cancel(); return; }
            }
        }
        catch (OperationCanceledException) when (session.IsCancellationRequested) { }
    }

    internal bool TryGetSettingsPad(out ushort buttons)
    {
        buttons = nativePadButtons;
        return nativePadAvailable;
    }
    public void ApplySettings()
    {
        settings = SettingsStore.Load();
        UpdatePreview();
        RestartNative();
        Topmost = settings.AlwaysOnTop;
        if (IsVisible) Position();
    }

    public bool RegisterConfiguredHotkey()
    {
        if (source == null) return false;
        if (registered == settings.Hotkey) return true;
        if (registered != null) Native.UnregisterHotKey(source.Handle, HotId);
        if (Native.Bind(source.Handle, HotId, settings.Hotkey))
        {
            registered = settings.Hotkey;
            hotkeyError = null;
            return true;
        }
        var previous = registered;
        registered = null;
        foreach (var fallback in new[] { previous, "Ctrl+Alt+K" })
        {
            if (fallback != null && Native.Bind(source.Handle, HotId, fallback))
            {
                registered = fallback;
                break;
            }
        }
        hotkeyError = registered == null ? UiLanguage.Text("Горячая клавиша недоступна · открывайте через трей", "Shortcut unavailable · open from the tray")
                                       : $"Сочетание занято · используется {registered}";
        return false;
    }

    public void ToggleKeyboard()
    {
        if (opening || (IsVisible && !closing)) { HideKeyboard(); return; }
        ShowKeyboard();
    }

    public void OpenFromTray() { if (!IsVisible || closing) ShowKeyboard(); }
    internal void HideForSettings() => HideKeyboard(false);

    void ShowKeyboard()
    {
        var foreground = Native.GetForegroundWindow();
        target = Native.IsExternal(foreground) || (foreground != IntPtr.Zero && foreground == verificationTarget) ? foreground : IntPtr.Zero;
        closing = false;
        opening = true;
        Topmost = settings.AlwaysOnTop;
        ResetModifiers();
        changedSelection = false;
        status.Text = hotkeyError ?? UiLanguage.Text("A  Выбрать     B  Стереть     X  Пробел     Y  Shift", "A  Select     B  Erase     X  Space     Y  Shift");
        Position();
        Show();
        Position();
        opening = false;
        padIndex = null;
        previousPad = direction = 0;
        stickX = stickY = padArmed = false;
        if (settings.PreviewEnabled) { inputPreview.CheckTarget(target); previewWatch.Start(); }
        pad.Start();
        Fade(1);
    }

    void HideKeyboard(bool animate = true)
    {
        if (!IsVisible || closing && animate) return;
        closing = true;
        Feedback.Cancel();
        CancelPress();
        previewWatch.Stop();
        inputPreview.Closed();
        pad.Stop();
        target = IntPtr.Zero;
        ResetModifiers();
        if (animate) Fade(0, () => { if (closing) Hide(); });
        else { BeginAnimation(OpacityProperty, null); Opacity = 0; Hide(); }
    }

    void Fade(double value, Action? complete = null)
    {
        if (value == 1 && !closing && Opacity == 1 && !HasAnimatedProperties) Opacity = 0;
        var animation = new DoubleAnimation(Opacity, value, TimeSpan.FromMilliseconds(175))
        { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } };
        if (complete != null) animation.Completed += (_, _) => complete();
        BeginAnimation(OpacityProperty, animation, HandoffBehavior.SnapshotAndReplace);
    }

    void Position()
    {
        if (source == null) return;
        var monitor = Native.MonitorFromWindow(target == IntPtr.Zero ? source.Handle : target, 2);
        var info = new Native.MonitorInfo { Size = System.Runtime.InteropServices.Marshal.SizeOf<Native.MonitorInfo>() };
        if (!Native.GetMonitorInfo(monitor, ref info)) return;
        var rect = info.Work;
        int inset = 4;
        double percent = double.IsFinite(settings.HeightPercent) ? Math.Clamp(settings.HeightPercent, 35, 42) : 39;
        int width = Math.Max(1, rect.Right - rect.Left - 2 * inset);
        int height = Math.Max(1, (int)((rect.Bottom - rect.Top) * percent / 100));
        Native.SetWindowPos(source.Handle, IntPtr.Zero, rect.Left + inset, rect.Bottom - height - inset, width, height, 0x214);
    }

    void DisplayChanged(object? sender, EventArgs e) => Dispatcher.BeginInvoke(() => { if (IsVisible) Position(); });
    void PowerChanged(object sender, PowerModeChangedEventArgs e)
    {
        if (e.Mode is PowerModes.Suspend or PowerModes.Resume)
            Dispatcher.BeginInvoke(() =>
            {
                HideKeyboard(false);
                Feedback.Cancel();
                StopNative();
                if (e.Mode == PowerModes.Resume && source != null)
                {
                    Native.UnregisterHotKey(source.Handle, HotId);
                    registered = null;
                    RegisterConfiguredHotkey();
                    RestartNative();
                }
            });
    }

    IntPtr WindowMessage(IntPtr hwnd, int message, IntPtr w, IntPtr l, ref bool handled)
    {
        switch (message)
        {
            case 0x0312 when w.ToInt32() == HotId:
                ToggleKeyboard(); handled = true; break;
            case 0x0021: // WM_MOUSEACTIVATE
                handled = true; return new IntPtr(3);
            case 0x024B: // WM_POINTERACTIVATE
                handled = true; return new IntPtr(3);
            case 0x02E0: // WM_DPICHANGED
            case 0x001A: // work-area/settings change
                Dispatcher.BeginInvoke(() => { if (IsVisible) Position(); });
                break;
        }
        return IntPtr.Zero;
    }

    bool TargetIsReady()
    {
        if (target != IntPtr.Zero && Native.GetForegroundWindow() == target && (Native.IsExternal(target) || target == verificationTarget)) return true;
        status.Text = UiLanguage.Text("Окно ввода сменилось · поставьте курсор и откройте клавиатуру снова", "Focus moved · place the cursor and reopen the keyboard");
        return false;
    }

    void ResetModifiers()
    {
        shift = ctrl = alt = false;
        Refresh();
    }

    void SendKey(KeySpec k, bool feedback = true)
    {
        if (feedback && k.Id != "HIDE" && IsVisible) Feedback.Pulse(settings, k.Id is "ENTER" or "BACK" or "SPACE");
        switch (k.Id)
        {
            case "NUMBERS": SetPage(Page.Numbers, "MORE"); return;
            case "MORE": SetPage(page == Page.Numbers ? Page.Extended : Page.Numbers, "MORE"); return;
            case "LETTERS": SetPage(Page.Letters, "NUMBERS"); return;
            case "LANG": ru = !ru; ResetModifiers(); return;
            case "HIDE": HideKeyboard(); return;
            case "SHIFT": shift = !shift; Refresh(); return;
            case "CAPS": caps = !caps; Refresh(); return;
            case "CTRL": ctrl = !ctrl; Refresh(); return;
            case "ALT": alt = !alt; Refresh(); return;
        }
        if (!TargetIsReady()) { ResetModifiers(); return; }
        char? symbol = k.Symbol(ru, shift, caps);
        bool mirror = inputPreview.CheckTarget(target);
        var sent = Native.Send(k.VirtualKey, symbol, shift, ctrl, alt);
        if (sent && mirror && inputPreview.CheckTarget(target)) inputPreview.Record(k, symbol, ctrl || alt);
        if (!sent) status.Text = UiLanguage.Text("Windows не приняла ввод · проверьте права целевого приложения", "Windows rejected the input · check the target app permissions");
        // Keep the layer for a held character. Ctrl and Alt are always one-shot.
        if (held == null) ResetModifiers();
    }

    void BeginPress(Keycap cap)
    {
        if (closing) return;
        CancelPress();
        if (cap.Spec.Repeats && !ctrl && !alt)
        {
            held = cap;
            SendKey(cap.Spec);
            repeat.Interval = TimeSpan.FromMilliseconds(390);
            repeat.Start();
        }
        else SendKey(cap.Spec);
    }
    void CancelPress()
    {
        repeat.Stop();
        if (held != null) { held = null; ResetModifiers(); }
    }

    bool changedSelection;
    void PollController()
    {
        ushort buttons; short x = 0, y = 0;
        if (nativePadAvailable) buttons = nativePadButtons;
        else if (!Native.ReadPad(ref padIndex, out buttons, out x, out y))
        { padArmed = false; direction = 0; return; }
        if (!padArmed)
        {
            padArmed = buttons == 0 && Math.Abs((int)x) < 11500 && Math.Abs((int)y) < 11500;
            previousPad = 0;
            return;
        }
        stickX = Math.Abs((int)x) > (stickX ? 11500 : 17500);
        stickY = Math.Abs((int)y) > (stickY ? 11500 : 17500);
        var nav = (ushort)(buttons & 15);
        if (nav == 0)
            nav = Math.Abs((int)x) >= Math.Abs((int)y) ? (ushort)(!stickX ? 0 : x > 0 ? 8 : 4)
                                                     : (ushort)(!stickY ? 0 : y > 0 ? 1 : 2);
        long now = Environment.TickCount64;
        if (nav != 0 && (nav != direction || now >= nextDirection))
        {
            Navigate(nav);
            nextDirection = now + (nav == direction ? 95 : 300);
        }
        direction = nav;
        ushort pressed = (ushort)(buttons & ~previousPad);
        previousPad = buttons;
        if ((pressed & 0x1000) != 0)
        {
            changedSelection = true;
            Flash(rows[row][column]);
        }
        if ((pressed & 0x2000) != 0) Flash(Key("BACK"));
        if ((pressed & 0x4000) != 0) Flash(Key("SPACE"));
        if ((pressed & 0x8000) != 0) Flash(Key(page == Page.Letters ? "SHIFT" : "MORE"));
        Refresh();
    }

    Keycap Key(string id) => rows.SelectMany(r => r).First(k => k.Spec.Id == id);
    void Flash(Keycap cap) { cap.Pulse(); SendKey(cap.Spec); }
    void Navigate(ushort nav)
    {
        var current = rows[row][column];
        if ((nav & 3) != 0)
        {
            row = (row + ((nav & 1) != 0 ? rows.Count - 1 : 1)) % rows.Count;
            column = Enumerable.Range(0, rows[row].Count).MinBy(i => Math.Abs(rows[row][i].Center - current.Center));
        }
        else column = (column + ((nav & 4) != 0 ? rows[row].Count - 1 : 1)) % rows[row].Count;
        if (settings.HapticsNavigation) Feedback.Pulse(settings, navigation: true);
        changedSelection = true;
        Refresh();
    }

    void Build()
    {
        var panel = new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(27, 24, 43)),
            BorderBrush = new SolidColorBrush(Color.FromRgb(85, 72, 110)),
            BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(18),
            Padding = new Thickness(13, 6, 13, 9)
        };
        var grid = keyGrid = new Grid();
        paletteLayout = new DockPanel();
        paletteLayout.Children.Add(inputPreview);
        paletteLayout.Children.Add(grid);
        panel.Child = paletteLayout;
        Content = palettePanel = panel;
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(.48, GridUnitType.Star) });
        var header = new DockPanel { Margin = new Thickness(6, 0, 6, 0) };
        var brand = new TextBlock { Text = "DECK KEYBOARD", FontWeight = FontWeights.Bold, Foreground = Brushes.White,
                                    VerticalAlignment = VerticalAlignment.Center, FontSize = 12 };
        header.Children.Add(paletteBrand = brand);
        status.TextAlignment = TextAlignment.Right;
        status.VerticalAlignment = VerticalAlignment.Center;
        status.TextTrimming = TextTrimming.CharacterEllipsis;
        status.FontSize = 11;
        var eye = new Button { Focusable = false, IsTabStop = false, Width = 36, Height = 22,
            Margin = new Thickness(8, 0, 0, 0), Background = KeyboardTheme.Brush("#16304A"),
            BorderBrush = KeyboardTheme.Brush("#46718F"), ToolTip = UiLanguage.Text("Показать или скрыть предпросмотр текста", "Toggle text preview") };
        var shape = new System.Windows.Shapes.Path
        {
            Data = Geometry.Parse("M1,8 C5,1 15,1 19,8 C15,15 5,15 1,8 Z M13,8 A3,3 0 1 1 7,8 A3,3 0 1 1 13,8"),
            Stroke = ShellPalette.Accent, StrokeThickness = 1.5, Width = 20, Height = 15, Stretch = Stretch.Uniform
        };
        eye.Content = shape;
        System.Windows.Automation.AutomationProperties.SetName(eye, UiLanguage.Text("Предпросмотр текста", "Text preview"));
        eye.Click += (_, _) =>
        {
            var cfg = SettingsStore.Load();
            cfg.PreviewEnabled = !settings.PreviewEnabled;
            try
            {
                SettingsStore.Save(cfg);
                settings.PreviewEnabled = cfg.PreviewEnabled;
                UpdatePreview();
                if (cfg.PreviewEnabled) { inputPreview.CheckTarget(target); previewWatch.Start(); }
            }
            catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException)
            { status.Text = UiLanguage.Text("Не удалось сохранить предпросмотр", "Could not save text preview"); }
        };
        DockPanel.SetDock(eye, Dock.Right);
        header.Children.Add(eye);
        header.Children.Add(status);
        grid.Children.Add(header);
        BuildRows();
    }

    void SetPage(Page next, string selectionId)
    {
        CancelPress();
        shift = ctrl = alt = false;
        page = next;
        BuildRows();
        for (int r = 0; r < rows.Count; r++)
        {
            int c = rows[r].FindIndex(cap => cap.Spec.Id == selectionId);
            if (c >= 0) { row = r; column = c; break; }
        }
        ApplyTheme(activeTheme);
        Refresh();
    }

    void BuildRows()
    {
        var grid = keyGrid;
        grid.Children.RemoveRange(1, grid.Children.Count - 1);
        while (grid.RowDefinitions.Count > 1) grid.RowDefinitions.RemoveAt(grid.RowDefinitions.Count - 1);
        rows.Clear();
        row = column = 0;
        var layout = page switch { Page.Numbers => Layout.Numbers, Page.Extended => Layout.Extended, _ => Layout.Rows };
        foreach (var specs in layout)
        {
            grid.RowDefinitions.Add(new RowDefinition());
            var line = new Grid();
            Grid.SetRow(line, grid.RowDefinitions.Count - 1);
            grid.Children.Add(line);
            var keys = new List<Keycap>();
            double sum = specs.Sum(x => x.Weight), start = 0;
            foreach (var spec in specs)
            {
                var cap = new Keycap(spec, (start + spec.Weight / 2) / sum);
                start += spec.Weight;
                cap.Pressed += BeginPress;
                cap.Released += released => { if (held == released) CancelPress(); };
                Grid.SetColumn(cap, keys.Count);
                line.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(spec.Weight, GridUnitType.Star) });
                line.Children.Add(cap);
                keys.Add(cap);
            }
            rows.Add(keys);
        }
        Refresh();
    }

    internal void ApplyTheme(KeyboardTheme theme)
    {
        activeTheme = theme;
        UpdatePreview();
        palettePanel.Background = GameArt.Panel(theme);
        palettePanel.BorderBrush = KeyboardTheme.Brush(ReferenceEquals(theme, KeyboardTheme.BuiltIns[1])
            ? "#55486E" : theme.Normal);
        palettePanel.CornerRadius = new CornerRadius(theme.Radius + 8);
        palettePanel.Opacity = theme.Opacity;
        paletteBrand.Foreground = status.Foreground = KeyboardTheme.Brush(KeyboardTheme.Contrast(theme.Background));
        foreach (var cap in rows.SelectMany(line => line)) cap.ApplyTheme(theme);
    }

    void UpdatePreview()
    {
        DockPanel.SetDock(inputPreview, settings.PreviewBottom ? Dock.Bottom : Dock.Top);
        inputPreview.Height = Math.Clamp(settings.PreviewFontSize, 11, 24) + 10;
        inputPreview.Configure(settings, activeTheme);
        if (!settings.PreviewEnabled) previewWatch.Stop();
    }

    internal void EnableVerificationPreview()
    {
        settings.PreviewEnabled = true;
        settings.PreviewPrivate = false;
        UpdatePreview();
    }

    internal void UseCaptureSettings(bool preview)
    {
        settings = new Settings { HeightPercent = 40, PreviewEnabled = preview };
        SetPreviewLanguage(false);
        UpdatePreview();
    }

    internal bool PreviewMatches(string value) => inputPreview.Matches(value);
    internal void ClearVerificationPreview() => inputPreview.Clear();

    void Refresh()
    {
        for (int r = 0; r < rows.Count; r++)
        for (int c = 0; c < rows[r].Count; c++)
        {
            var key = rows[r][c];
            key.Update(ru, shift, caps, key.Spec.Id switch
            {
                "SHIFT" => shift, "CAPS" => caps, "CTRL" => ctrl, "ALT" => alt, _ => false
            }, changedSelection && row == r && column == c);
        }
    }

    internal void SetVerificationTarget(IntPtr host) { verificationTarget = host; }
    internal void VerifyKey(string id) => SendKey(Key(id).Spec);
    internal void SetPreviewLanguage(bool russian) { ru = russian; Refresh(); }
}
