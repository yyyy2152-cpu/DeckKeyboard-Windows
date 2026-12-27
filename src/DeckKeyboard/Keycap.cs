using System;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace DeckKeyboard;

internal record KeySpec(string Id, ushort VirtualKey = 0, double Weight = 1, int Color = 0,
    string En = "", string Ru = "", bool Repeats = false, string Hint = "")
{
    public char? Symbol(bool ru, bool shift, bool caps)
    {
        if (Id.StartsWith("SYMBOL:", StringComparison.Ordinal)) return En[0];
        string pair = ru ? Ru : En;
        if (pair.Length != 2) return null;
        return pair[(char.IsLetter(pair[0]) ? shift ^ caps : shift) ? 1 : 0];
    }
}
internal static class Layout
{
    static KeySpec Key(string id, ushort vk = 0, double w = 1, int color = 2,
                       string label = "", string ru = "", bool repeat = false, string hint = "") =>
        new(id, vk, w, color, label, ru == "" ? label : ru, repeat, hint);
    static KeySpec Char(char vk, string en, string ru) => Key(en, vk, 1, 0, en, ru, true);
    static KeySpec Oem(ushort vk, string en, string ru) => Key(en, vk, 1, 1, en, ru, true);
    static KeySpec[] Letters(string latin, string russian) => latin.Zip(russian, (e, r) =>
        Char(e, $"{char.ToLowerInvariant(e)}{e}", $"{char.ToLowerInvariant(r)}{r}")).ToArray();

    internal static readonly KeySpec[][] Rows =
    [
        [Key("ESC", 27, 1, 4, "Esc"), Oem(0xC0, "`~", "ёЁ"),
         .. "1234567890".Select((c,i) => Key(c.ToString(), c, 1, 1, $"{c}{"!@#$%^&*()"[i]}", $"{c}{"!\"№;%:?*()"[i]}", true)),
         Oem(0xBD, "-_", "-_"), Oem(0xBB, "=+", "=+"), Key("BACK", 8, 1.65, 5, "⌫", repeat: true, hint: "B")],
        [Key("TAB", 9, 1.4, 2, "Tab"), .. Letters("QWERTYUIOP", "ЙЦУКЕНГШЩЗ"),
         Oem(0xDB, "[{", "хХ"), Oem(0xDD, "]}", "ъЪ"), Oem(0xDC, "\\|", "\\/"), Key("DEL", 46, 1.2, 4, "Del", repeat: true)],
        [Key("CAPS", 0, 1.7, 2, "Caps"), .. Letters("ASDFGHJKL", "ФЫВАПРОЛД"),
         Oem(0xBA, ";:", "жЖ"), Oem(0xDE, "'\"", "эЭ"), Key("ENTER", 13, 2.45, 3, "Enter")],
        [Key("SHIFT", 0, 2.15, 2, "⇧ Shift", hint: "Y"), .. Letters("ZXCVBNM", "ЯЧСМИТЬ"),
         Oem(0xBC, ",<", "бБ"), Oem(0xBE, ".>", "юЮ"), Oem(0xBF, "/?", ".,"),
         Key("UP", 38, 1.1, 1, "↑", repeat: true), Key("HIDE", 0, 1.7, 5, "Hide", "Скрыть")],
        [Key("CTRL", 0, 1.55, 2, "Ctrl"), Key("ALT", 0, 1.35, 2, "Alt"),
         Key("LANG", 0, 1.65, 3, "RU / EN"), Key("NUMBERS", 0, 1.55, 3, "?123"),
         Key("SPACE", 32, 4.7, 0, "Space", "Пробел", true, "X"),
         Key("LEFT", 37, 1.2, 1, "←", repeat: true), Key("DOWN", 40, 1.2, 1, "↓", repeat: true),
         Key("RIGHT", 39, 1.2, 1, "→", repeat: true)]
    ];

    static KeySpec[] Symbols(string characters) => characters.Select(c =>
        Key("SYMBOL:" + c, 0, 1, char.IsDigit(c) ? 1 : 0, c.ToString(), repeat: true)).ToArray();

    internal static readonly KeySpec[][] Numbers =
    [
        [Key("ESC", 27, 1.2, 4, "Esc"), .. Symbols("1234567890"), Key("BACK", 8, 1.6, 5, "⌫", repeat: true, hint: "B")],
        [Key("TAB", 9, 1.2, 2, "Tab"), .. Symbols("@#$%&-+()_"), Key("DEL", 46, 1.6, 4, "Del", repeat: true)],
        [.. Symbols("!?.,:;|\"'/"), Key("ENTER", 13, 2.2, 3, "Enter")],
        [Key("MORE", 0, 2, 2, "=\\<", hint: "Y"), .. Symbols("*=<>[]{}"), Key("HIDE", 0, 1.7, 5, "Hide", "Скрыть")],
        SymbolControls()
    ];

    internal static readonly KeySpec[][] Extended =
    [
        [Key("ESC", 27, 1.2, 4, "Esc"), .. Symbols("€£¥₽¢₹₩₿¤№"), Key("BACK", 8, 1.6, 5, "⌫", repeat: true, hint: "B")],
        [Key("TAB", 9, 1.2, 2, "Tab"), .. Symbols("©®™§¶°µ✓•…"), Key("DEL", 46, 1.6, 4, "Del", repeat: true)],
        [.. Symbols("±×÷≠≈≤≥∞√∑"), Key("ENTER", 13, 2.2, 3, "Enter")],
        [Key("MORE", 0, 2, 2, "?123", hint: "Y"), .. Symbols("«»–—^~`\\"), Key("HIDE", 0, 1.7, 5, "Hide", "Скрыть")],
        SymbolControls()
    ];

    static KeySpec[] SymbolControls() =>
    [
        Key("LETTERS", 0, 1.7, 3, "ABC", "АБВ"), Key("SPACE", 32, 6, 0, "Space", "Пробел", true, "X"),
        Key("LEFT", 37, 1.2, 1, "←", repeat: true), Key("DOWN", 40, 1.2, 1, "↓", repeat: true),
        Key("UP", 38, 1.2, 1, "↑", repeat: true), Key("RIGHT", 39, 1.2, 1, "→", repeat: true)
    ];
}

internal sealed class Keycap : Border
{
    static readonly string[] Tops = ["#FFF9F1", "#B8EEFF", "#D2B9FF", "#FFE079", "#FFC080", "#FF9299"];
    static readonly string[] Bottoms = ["#DDDAED", "#76BDD9", "#A180DE", "#E1AD48", "#D98752", "#C95A74"];
    readonly Border face;
    readonly TextBlock label, hint;
    readonly DispatcherTimer pulse = new() { Interval = TimeSpan.FromMilliseconds(105) };
    bool down, active, selected;
    Brush edge = Edge, selection = Selected, accent = Active;
    System.Windows.Media.Effects.DropShadowEffect? glow;
    KeyboardTheme? gameTheme;
    Brush[]? gameFaces;
    string? lastLabel, lastHint;
    public KeySpec Spec { get; }
    public double Center { get; }
    public event Action<Keycap>? Pressed;
    public event Action<Keycap>? Released;

    public Keycap(KeySpec spec, double center)
    {
        Spec = spec; Center = center;
        Margin = new Thickness(3);
        CornerRadius = new CornerRadius(10);
        Background = Brush("#0D0A18");
        Padding = new Thickness(0, 0, 0, 3);
        face = new Border
        {
            CornerRadius = new CornerRadius(9), BorderThickness = new Thickness(1),
            Background = new LinearGradientBrush(ColorOf(Tops[spec.Color]), ColorOf(Bottoms[spec.Color]), 90)
        };
        var layer = new Grid();
        face.Child = layer;
        Child = face;
        label = Text(FontWeights.SemiBold, 26);
        var scale = new Viewbox { StretchDirection = StretchDirection.DownOnly, Margin = new Thickness(5, 5, 5, 2), Child = label };
        layer.Children.Add(scale);
        hint = Text(FontWeights.Bold, 11);
        hint.VerticalAlignment = VerticalAlignment.Top;
        hint.HorizontalAlignment = HorizontalAlignment.Right;
        hint.Margin = new Thickness(0, 1, 5, 0);
        layer.Children.Add(hint);
        PreviewTouchDown += (_, e) =>
        {
            e.Handled = true;
            if (down || !e.TouchDevice.Capture(this)) return;
            StartPress();
        };
        PreviewTouchUp += (_, e) =>
        {
            e.Handled = true;
            if (e.TouchDevice.Captured != this) return;
            StopPress();
            e.TouchDevice.Capture(null);
        };
        LostTouchCapture += (_, _) => StopPress();
        PreviewMouseLeftButtonDown += (_, e) =>
        {
            e.Handled = true;
            if (down || !CaptureMouse()) return;
            StartPress();
        };
        PreviewMouseLeftButtonUp += (_, e) =>
        {
            e.Handled = true;
            if (!IsMouseCaptured) return;
            StopPress();
            ReleaseMouseCapture();
        };
        LostMouseCapture += (_, _) => StopPress();
        MouseEnter += (_, _) => Paint();
        MouseLeave += (_, _) => Paint();
        pulse.Tick += (_, _) => { pulse.Stop(); Paint(); };
        Paint();
    }

    static Color ColorOf(string hex) => (Color)ColorConverter.ConvertFromString(hex);
    static SolidColorBrush Brush(string hex) { var b = new SolidColorBrush(ColorOf(hex)); b.Freeze(); return b; }
    static readonly Brush Ink = Brush("#231931"), Edge = Brush("#886E9D"), Bright = Brush("#FFF4DC");
    static readonly Brush Selected = Brush("#61FFF3"), Active = Brush("#2B3377");
    static TextBlock Text(FontWeight weight, double size) => new()
    {
        Foreground = Ink, FontSize = size, FontWeight = weight,
        HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
    };
    void StartPress() { down = true; Paint(); Pressed?.Invoke(this); }
    void StopPress() { if (down) { down = false; Paint(); Released?.Invoke(this); } }
    internal void Pulse() { pulse.Stop(); pulse.Start(); Paint(); }
    internal void ApplyTheme(KeyboardTheme theme)
    {
        bool candy = ReferenceEquals(theme, KeyboardTheme.BuiltIns[1]);
        var top = ColorOf(candy ? Tops[Spec.Color] :
            theme.Accents?[Spec.Color] ?? (Spec.Color == 0 ? theme.Normal : theme.Function));
        var bottom = candy ? ColorOf(Bottoms[Spec.Color]) :
            Color.FromRgb((byte)(top.R * .86), (byte)(top.G * .86), (byte)(top.B * .86));
        var fill = new LinearGradientBrush(top, bottom, 90);
        fill.Freeze();
        face.Background = fill;
        CornerRadius = new CornerRadius(theme.Radius);
        face.CornerRadius = new CornerRadius(Math.Max(0, theme.Radius - 1));
        Padding = new Thickness(0, 0, 0, Math.Round(theme.Shadow * 4));
        Background = candy ? Brush("#0D0A18") : KeyboardTheme.Brush(theme.Background);
        label.Foreground = hint.Foreground = KeyboardTheme.Brush(theme.Ink);
        edge = candy ? Edge : new SolidColorBrush(bottom);
        selection = KeyboardTheme.Brush(theme.Selection);
        accent = candy ? Active : selection;
        glow = theme.Glow > 0 ? new System.Windows.Media.Effects.DropShadowEffect
        {
            Color = ColorOf(theme.Selection), ShadowDepth = 0, BlurRadius = 12, Opacity = theme.Glow
        } : null;
        glow?.Freeze();
        gameTheme = theme.Look == GameLook.None ? null : theme;
        gameFaces = gameTheme == null ? null :
            [GameArt.Key(theme, Spec.Color, false, false), GameArt.Key(theme, Spec.Color, false, true),
             GameArt.Key(theme, Spec.Color, true, false), GameArt.Key(theme, Spec.Color, true, true)];
        if (gameTheme != null)
        {
            Background = Brushes.Transparent;
            Padding = new Thickness(0);
            label.FontFamily = hint.FontFamily = new FontFamily(theme.Look is GameLook.Terminal or GameLook.Blocks ? "Consolas" : "Segoe UI");
        }
        else label.FontFamily = hint.FontFamily = new FontFamily("Segoe UI");
        Paint();
    }

    void Paint()
    {
        if (gameFaces != null && gameTheme != null)
        {
            bool pressed = down || pulse.IsEnabled;
            face.Background = gameFaces[(pressed ? 2 : 0) + (selected || active ? 1 : 0)];
            face.BorderThickness = new Thickness(0);
            face.CornerRadius = new CornerRadius(0);
            face.Effect = selected || active || pressed && gameTheme.Look is GameLook.Fire or GameLook.City ? glow : null;
            face.RenderTransform = pressed ? gameTheme.Look switch
            {
                GameLook.Speed => new TranslateTransform(2, 1),
                GameLook.Miami => new ScaleTransform(.96, .88, ActualWidth / 2, ActualHeight / 2),
                GameLook.Terminal or GameLook.City => Transform.Identity,
                _ => new TranslateTransform(0, 2)
            } : Transform.Identity;
            face.Opacity = 1;
            return;
        }
        face.BorderBrush = selected ? selection : active ? accent : IsMouseOver ? Bright : edge;
        face.Effect = active || selected ? glow : null;
        face.BorderThickness = new Thickness(active || selected ? 3 : 1);
        face.RenderTransform = down || pulse.IsEnabled ? new TranslateTransform(0, 2) : Transform.Identity;
        face.Opacity = down || pulse.IsEnabled ? .82 : 1;
    }
    internal void Update(bool ru, bool shift, bool caps, bool isActive, bool isSelected)
    {
        var value = Spec.Symbol(ru, shift, caps)?.ToString() ?? (ru ? Spec.Ru : Spec.En);
        string pair = ru ? Spec.Ru : Spec.En;
        var secondary = Spec.Hint != "" ? Spec.Hint :
            pair.Length == 2 && !char.IsLetter(pair[0]) ? (shift ? pair[0] : pair[1]).ToString() : "";
        if (lastLabel != value)
        {
            label.Text = lastLabel = value;
            AutomationProperties.SetName(this, value);
        }
        if (lastHint != secondary) hint.Text = lastHint = secondary;
        if (active == isActive && selected == isSelected) return;
        active = isActive; selected = isSelected;
        Paint();
    }
}
