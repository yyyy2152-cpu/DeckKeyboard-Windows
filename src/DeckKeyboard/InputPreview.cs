using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace DeckKeyboard;

internal sealed class InputPreview : Border
{
    readonly StringBuilder text = new();
    readonly TextBlock content = new() { TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
    readonly TextBlock label = new() { FontSize = 10, VerticalAlignment = VerticalAlignment.Center };
    readonly ScrollViewer scroll;
    IntPtr focus;
    Settings settings = new();
    internal bool Matches(string expected) => text.ToString() == expected;

    internal InputPreview()
    {
        Margin = new Thickness(3, 2, 3, 2);
        Padding = new Thickness(7, 0, 3, 0);
        CornerRadius = new CornerRadius(8);
        var row = new DockPanel();
        Child = row;
        DockPanel.SetDock(label, Dock.Right);
        row.Children.Add(label);
        AddAction(row, UiLanguage.Text("Очистить", "Clear"), Clear);
        AddAction(row, UiLanguage.Text("Приватно", "Private"), () =>
        {
            settings.PreviewPrivate = !settings.PreviewPrivate;
            var saved = SettingsStore.Load();
            saved.PreviewPrivate = settings.PreviewPrivate;
            try { SettingsStore.Save(saved); } catch (System.IO.IOException) { } catch (UnauthorizedAccessException) { }
            Clear();
        });
        scroll = new ScrollViewer { Content = content, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Focusable = false };
        row.Children.Add(scroll);
        Render();
    }

    static void AddAction(DockPanel row, string name, Action action)
    {
        // A non-focusable control and a single press path for touch or mouse.
        var button = new Button { Content = name, Focusable = false, IsTabStop = false,
            Margin = new Thickness(3, 2, 3, 2), Padding = new Thickness(6, 0, 6, 0), FontSize = 11 };
        button.Click += (_, _) => action();
        DockPanel.SetDock(button, Dock.Right);
        row.Children.Add(button);
    }

    internal void Configure(Settings current, KeyboardTheme theme)
    {
        settings = current;
        var fill = new SolidColorBrush(KeyboardTheme.ColorOf(theme.Background))
        { Opacity = double.IsFinite(settings.PreviewOpacity) ? Math.Clamp(settings.PreviewOpacity, .25, 1) : .88 };
        fill.Freeze();
        Background = fill;
        BorderBrush = KeyboardTheme.Brush(theme.Selection);
        BorderThickness = new Thickness(1);
        label.Foreground = content.Foreground = KeyboardTheme.Brush(KeyboardTheme.Contrast(theme.Background));
        content.FontSize = Math.Clamp(settings.PreviewFontSize, 11, 24);
        if (!settings.PreviewEnabled || settings.PreviewPrivate) Clear();
        Visibility = settings.PreviewEnabled ? Visibility.Visible : Visibility.Collapsed;
        Render();
    }

    internal void Clear()
    {
        for (int i = 0; i < text.Length; i++) text[i] = '\0';
        text.Clear();
        Render();
    }

    internal void Closed()
    {
        if (settings.PreviewClearOnHide) Clear();
    }

    internal bool CheckTarget(IntPtr target)
    {
        if (!settings.PreviewEnabled || settings.PreviewPrivate) return false;
        var next = GetFocus(target);
        if (next != focus) { focus = next; Clear(); }
        if (next == IntPtr.Zero || IsProtectedEdit(next))
        {
            if (text.Length != 0) Clear();
            label.Text = next == IntPtr.Zero ? UiLanguage.Text("Нет поля", "No input field") : UiLanguage.Text("Защищённое поле", "Protected field");
            content.Text = "";
            return false;
        }
        label.Text = UiLanguage.Text("Ввод Deck", "Deck input");
        return true;
    }

    internal void Record(KeySpec key, char? symbol, bool shortcut)
    {
        if (shortcut || key.Id is "LEFT" or "RIGHT" or "UP" or "DOWN" or "TAB" or "DEL")
        { Clear(); return; }
        if (key.Id == "BACK")
        {
            if (text.Length > 0) { text[text.Length - 1] = '\0'; text.Length--; }
        }
        else if (symbol is char value) text.Append(value);
        else if (key.Id == "SPACE") text.Append(' ');
        else if (key.Id == "ENTER") text.Append('\n');
        else return;
        if (text.Length > 4096) text.Remove(0, text.Length - 4096);
        Render();
    }

    void Render()
    {
        label.Text = settings.PreviewPrivate ? UiLanguage.Text("Приватный режим", "Private mode") : UiLanguage.Text("Ввод Deck", "Deck input");
        content.Text = settings.PreviewEnabled && !settings.PreviewPrivate ? text.ToString() + "▏" : "";
        scroll?.ScrollToEnd();
    }

    static IntPtr GetFocus(IntPtr target)
    {
        if (target == IntPtr.Zero || target != Native.GetForegroundWindow()) return IntPtr.Zero;
        uint thread = GetWindowThreadProcessId(target, IntPtr.Zero);
        var gui = new GuiThreadInfo { Size = Marshal.SizeOf<GuiThreadInfo>() };
        return thread != 0 && GetGUIThreadInfo(thread, ref gui) ? gui.Focus : IntPtr.Zero;
    }

    static bool IsProtectedEdit(IntPtr window)
    {
        var name = new StringBuilder(128);
        GetClassName(window, name, name.Capacity);
        string type = name.ToString();
        if (type.Length == 0) return true;
        return (type.Equals("Edit", StringComparison.OrdinalIgnoreCase) || type.StartsWith("RichEdit", StringComparison.OrdinalIgnoreCase))
               && (Native.GetWindowLong(window, -16) & 0x20) != 0;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct GuiThreadInfo
    {
        public int Size, Flags;
        public IntPtr Active, Focus, Capture, MenuOwner, MoveSize, Caret;
        public int Left, Top, Right, Bottom;
    }
    [DllImport("user32.dll")] static extern bool GetGUIThreadInfo(uint thread, ref GuiThreadInfo info);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window, IntPtr unused);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr window, StringBuilder name, int size);
}
