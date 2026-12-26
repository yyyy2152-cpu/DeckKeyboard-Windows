using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows.Media;

namespace DeckKeyboard;

internal sealed record KeyboardTheme
{
    public string Name { get; init; } = "Candy";
    public string Background { get; init; } = "#1B182B";
    public string Normal { get; init; } = "#FFF9F1";
    public string Function { get; init; } = "#D2B9FF";
    public string Ink { get; init; } = "#231931";
    public string Selection { get; init; } = "#61FFF3";
    public double Opacity { get; init; } = 1;
    public double Radius { get; init; } = 10;
    public double Shadow { get; init; } = .75;
    public double Glow { get; init; }
    public string[]? Accents { get; init; }

    internal static readonly KeyboardTheme[] BuiltIns =
    [
        Palette("Deck Classic", "#0D1726", "#243D5B", "#385676", "#F2F7FC", "#59CEFF", "#305474", "#385676", "#376785", "#4A567C", "#654362"),
        new(),
        Palette("OLED Black", "#000000", "#141414", "#252525", "#FFFFFF", "#82FCF0", "#202020", "#292929", "#2B3437", "#30303A", "#372730"),
        Palette("Cyberpunk", "#13121C", "#FFF14B", "#64FFF4", "#1D102F", "#FF55B5", "#FFEF5C", "#60FFEE", "#FF68B7", "#FFCE54", "#FF8FCF") with { Glow = .65 },
        Palette("Retro 90s", "#B6A790", "#F7EAD5", "#DCCCAB", "#362A21", "#2C675C", "#EBDBBD", "#DCCCAB", "#F1DDAF", "#E0C8A8", "#D5AF9E") with { Radius = 5 },
        Palette("Neon Purple", "#11071C", "#392050", "#562781", "#FAECFF", "#F68AFF", "#452463", "#562781", "#622D88", "#4F3A86", "#76305E") with { Glow = .7 }
    ];

    static KeyboardTheme Palette(string name, string bg, string normal, string function, string ink, string selected, params string[] accents) =>
        new() { Name = name, Background = bg, Normal = normal, Function = function, Ink = ink, Selection = selected,
                Accents = [normal, .. accents] };

    internal static Color ColorOf(string hex) => (Color)ColorConverter.ConvertFromString(hex);
    internal static SolidColorBrush Brush(string hex)
    {
        var brush = new SolidColorBrush(ColorOf(hex)); brush.Freeze(); return brush;
    }
    internal static string Hex(Color color) => $"#{color.R:X2}{color.G:X2}{color.B:X2}";
    internal static string Contrast(string bg)
    {
        var c = ColorOf(bg);
        return (c.R * .299 + c.G * .587 + c.B * .114) > 145 ? "#211C26" : "#FFFFFF";
    }
    internal static bool IsHex(string? value) =>
        value?.Length == 7 && value[0] == '#' && value.Skip(1).All(Uri.IsHexDigit);

    internal static void Validate(KeyboardTheme theme, bool checkName = true)
    {
        if (checkName && (string.IsNullOrWhiteSpace(theme.Name) || theme.Name.Length > 60 || theme.Name.Any(char.IsControl)))
            throw new InvalidDataException("Введите имя темы (1–60 символов).");
        if (!new[] { theme.Background, theme.Normal, theme.Function, theme.Ink, theme.Selection }.All(IsHex) ||
            theme.Accents is { } colors && (colors.Length != 6 || !colors.All(IsHex)))
            throw new InvalidDataException("Цвет должен иметь формат #RRGGBB.");
        if (!InRange(theme.Opacity, .35, 1) || !InRange(theme.Radius, 0, 24) ||
            !InRange(theme.Shadow, 0, 1) || !InRange(theme.Glow, 0, 1))
            throw new InvalidDataException("Значения прозрачности, скругления, тени или свечения вне диапазона.");
    }
    static bool InRange(double value, double min, double max) => double.IsFinite(value) && value >= min && value <= max;
}

internal sealed record ThemeConfig
{
    public string Active { get; init; } = "Candy";
    public List<KeyboardTheme> Custom { get; init; } = [];
    internal IEnumerable<KeyboardTheme> All => KeyboardTheme.BuiltIns.Concat(Custom);
    internal KeyboardTheme Current => All.FirstOrDefault(x => Same(x.Name, Active)) ?? KeyboardTheme.BuiltIns[1];
    internal static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    internal void Validate()
    {
        if (Custom is null || Custom.Count > 100) throw new InvalidDataException("Допустимо до 100 пользовательских тем.");
        foreach (var theme in Custom)
        {
            if (theme is null) throw new InvalidDataException("Некорректная запись темы.");
            KeyboardTheme.Validate(theme);
        }
        if (All.Select(t => t.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count() != All.Count())
            throw new InvalidDataException("Имя темы уже используется.");
    }
}

internal static class ThemeStore
{
    static string ConfigPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "DeckKeyboard", "themes.json");
    static JsonSerializerOptions Options { get; } = new() { WriteIndented = true };
    internal static ThemeConfig Load() => LoadFrom(ConfigPath);
    internal static ThemeConfig LoadFrom(string path)
    {
        try
        {
            var config = JsonSerializer.Deserialize<ThemeConfig>(Read(path, 256000), Options) ?? new();
            config.Validate(); return config;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or InvalidDataException)
        { return new(); }
    }
    internal static void Save(ThemeConfig config) => SaveTo(ConfigPath, config);
    internal static void SaveTo(string path, ThemeConfig config)
    {
        config.Validate(); Write(path, config);
    }
    internal static void Export(string path, KeyboardTheme theme)
    {
        KeyboardTheme.Validate(theme); Write(path, theme);
    }
    internal static KeyboardTheme Import(string path)
    {
        using var doc = JsonDocument.Parse(Read(path, 16000));
        if (doc.RootElement.ValueKind != JsonValueKind.Object ||
            !new[] { "Name", "Background", "Normal", "Function", "Ink", "Selection", "Opacity", "Radius", "Shadow", "Glow" }
                .All(key => doc.RootElement.TryGetProperty(key, out _)))
            throw new InvalidDataException("Файл должен содержать экспортированную тему Deck Keyboard.");
        var theme = doc.RootElement.Deserialize<KeyboardTheme>(Options)!;
        KeyboardTheme.Validate(theme);
        return theme;
    }
    static string Read(string path, long limit)
    {
        using var file = File.OpenRead(path);
        if (file.Length > limit) throw new InvalidDataException("Файл темы слишком большой.");
        using var reader = new StreamReader(file);
        return reader.ReadToEnd();
    }
    static void Write<T>(string path, T value)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporary, JsonSerializer.Serialize(value, Options));
            File.Move(temporary, path, overwrite: true);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }
}
