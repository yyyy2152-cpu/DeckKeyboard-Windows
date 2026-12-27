using System;
using System.Windows;
using System.Windows.Media;

namespace DeckKeyboard;

internal enum GameLook { None, Mushroom, Speed, Blocks, Miami, Terminal, Fire, Console, City }

internal static class GameArt
{
    static Geometry Shape(string path)
    {
        var g = Geometry.Parse(path);
        g.Freeze();
        return g;
    }

    static readonly Geometry[] Faces =
    [
        Shape("M0,0 H100 V52 H0 Z"),
        Shape("M14,2 Q4,2 3,16 L1,31 Q0,48 16,50 H84 Q100,48 99,31 L97,16 Q96,2 86,2 Z"),
        Shape("M15,2 H98 L86,50 H2 Z"),
        Shape("M1,1 H99 V51 H1 Z"),
        Shape("M24,2 H76 A24,24 0 0 1 76,50 H24 A24,24 0 0 1 24,2 Z"),
        Shape("M9,2 H91 L98,9 V43 L91,50 H9 L2,43 V9 Z"),
        Shape("M2,9 L13,2 H90 L98,13 V39 L88,50 H12 L2,42 Z"),
        Shape("M18,2 H82 Q98,2 98,19 V33 Q98,50 82,50 H18 Q2,50 2,33 V19 Q2,2 18,2 Z"),
        Shape("M2,2 H86 L98,14 V50 H14 L2,38 Z")
    ];

    internal static Brush Panel(KeyboardTheme theme)
    {
        var look = theme.Look;
        if (look == GameLook.None) return KeyboardTheme.Brush(theme.Background);
        var bg = KeyboardTheme.Brush(theme.Background);
        var line = KeyboardTheme.Brush(theme.Selection);
        var g = new DrawingGroup();
        using (var dc = g.Open())
        {
            dc.DrawRectangle(bg, null, new Rect(0, 0, 120, 80));
            dc.PushOpacity(look == GameLook.Terminal ? .12 : .20);
            var pen = new Pen(line, 1);
            switch (look)
            {
                case GameLook.Mushroom:
                    dc.DrawEllipse(line, null, new Point(30, 20), 8, 8);
                    dc.DrawEllipse(line, null, new Point(90, 60), 13, 13);
                    break;
                case GameLook.Speed:
                    for (int i = -40; i < 120; i += 18) dc.DrawLine(pen, new Point(i, 80), new Point(i + 80, 0));
                    break;
                case GameLook.Blocks:
                    for (int i = 0; i < 120; i += 20)
                    for (int j = 0; j < 80; j += 20)
                        dc.DrawRectangle((i + j) % 40 == 0 ? line : null, pen, new Rect(i, j, 20, 20));
                    break;
                case GameLook.Miami:
                    for (int i = 10; i < 80; i += 12) dc.DrawLine(pen, new Point(0, i), new Point(120, i));
                    dc.DrawGeometry(null, pen, Shape("M0,80 L60,0 L120,80"));
                    break;
                case GameLook.Terminal:
                    for (int i = 2; i < 80; i += 5) dc.DrawLine(pen, new Point(0, i), new Point(120, i));
                    break;
                case GameLook.Fire:
                    dc.DrawGeometry(line, null, Shape("M0,80 L25,49 39,59 62,13 73,56 103,30 98,62 120,51 V80 Z"));
                    break;
                case GameLook.Console:
                    for (int i = 14; i < 120; i += 25)
                    { dc.DrawEllipse(null, pen, new Point(i, 22), 6, 6); dc.DrawRectangle(null, pen, new Rect(i - 6, 50, 12, 12)); }
                    break;
                case GameLook.City:
                    dc.DrawGeometry(null, pen, Shape("M0,15 H35 L52,32 H92 L113,11 H120 M0,62 H20 L36,45 H70 L90,65 H120"));
                    dc.DrawEllipse(line, null, new Point(52, 32), 3, 3);
                    dc.DrawEllipse(line, null, new Point(90, 65), 3, 3);
                    break;
            }
            dc.Pop();
        }
        var brush = new DrawingBrush(g) { TileMode = TileMode.Tile, Viewport = new Rect(0, 0, 120, 80), ViewportUnits = BrushMappingMode.Absolute };
        brush.Freeze();
        return brush;
    }

    internal static Brush Key(KeyboardTheme theme, int color, bool pressed, bool selected)
    {
        var look = theme.Look;
        var shape = Faces[(int)look];
        var top = KeyboardTheme.ColorOf(theme.Accents?[color] ?? (color == 0 ? theme.Normal : theme.Function));
        double factor = pressed ? look switch { GameLook.Terminal => 1.65, GameLook.Fire => 1.45, GameLook.City => 1.35, _ => .77 } : 1;
        Color Tone(double strength) => Color.FromRgb((byte)Math.Min(255, top.R * strength),
            (byte)Math.Min(255, top.G * strength), (byte)Math.Min(255, top.B * strength));
        var stroke = KeyboardTheme.Brush(selected || pressed && look is GameLook.Terminal or GameLook.City
            ? theme.Selection : KeyboardTheme.Hex(Tone(look == GameLook.Blocks ? .56 : 1.45)));
        var g = new DrawingGroup();
        using (var dc = g.Open())
        {
            dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, 100, 54));
            dc.PushTransform(new TranslateTransform(0, pressed ? 1 : (int)(theme.Shadow * 7)));
            dc.DrawGeometry(KeyboardTheme.Brush(look == GameLook.Terminal ? "#003719" : "#101024"), null, shape);
            dc.Pop();
            var fill = new LinearGradientBrush(Tone(factor), Tone(factor * (look == GameLook.Console ? .94 : .69)), look == GameLook.Speed ? 35 : 90);
            dc.DrawGeometry(fill, new Pen(stroke, selected ? 3 : look is GameLook.Blocks or GameLook.Fire ? 2 : 1), shape);
            dc.PushClip(shape);
            dc.PushOpacity(pressed ? .48 : .19);
            var pen = new Pen(KeyboardTheme.Brush(theme.Selection), look == GameLook.Terminal ? 1 : 2);
            switch (look)
            {
                case GameLook.Mushroom:
                    dc.DrawEllipse(Brushes.White, null, new Point(17, 15), 6, 6);
                    dc.DrawEllipse(Brushes.White, null, new Point(87, 39), 7, 7); break;
                case GameLook.Speed: dc.DrawGeometry(null, pen, Shape("M7,44 L24,4 M15,49 L34,3")); break;
                case GameLook.Blocks: dc.DrawGeometry(null, pen, Shape("M4,46 V5 H96 M8,42 V9 H21 M80,42 H94 V29")); break;
                case GameLook.Miami: dc.DrawGeometry(null, pen, Shape("M12,35 H87 M17,40 H82 M25,45 H75")); break;
                case GameLook.Terminal: dc.DrawGeometry(null, pen, Shape("M9,13 V8 H21 M78,8 H91 V13 M9,39 V44 H21 M78,44 H91 V39")); break;
                case GameLook.Fire: dc.DrawGeometry(null, pen, Shape("M5,44 L17,40 25,45 34,35 M73,18 L80,8 89,12 98,7")); break;
                case GameLook.Console: dc.DrawGeometry(null, pen, Shape("M17,7 H83 M22,44 H78")); break;
                case GameLook.City: dc.DrawGeometry(null, pen, Shape("M4,12 H16 L24,5 H42 M56,47 H79 L87,40 H97")); break;
            }
            dc.Pop();
            dc.Pop();
        }
        var brush = new DrawingBrush(g); brush.Freeze(); return brush;
    }
}
