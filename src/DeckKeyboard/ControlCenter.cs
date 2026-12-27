using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace DeckKeyboard;

internal static class ShellPalette
{
    internal static readonly Brush Accent = KeyboardTheme.Brush("#69D6FF");
    internal static readonly Brush Muted = KeyboardTheme.Brush("#ABBCD2");
    internal static readonly Brush Ink = KeyboardTheme.Brush("#EEF7FF");
}

internal sealed partial class ControlCenter : Window
{
    readonly MainWindow keyboard;
    readonly Action restart;
    readonly bool capture;
    readonly ScrollViewer scroll = new() { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false };
    readonly TextBlock pageTitle = new() { FontSize = 34, FontWeight = FontWeights.SemiBold };
    readonly List<Button> navigation = [];
    readonly DispatcherTimer pad = new() { Interval = TimeSpan.FromMilliseconds(30) };
    int pageIndex = -1;
    static readonly string[] Names = [UiLanguage.Text("Главная", "Home"), UiLanguage.Text("Внешний вид", "Appearance"), UiLanguage.Text("Игровые темы", "Game themes"), UiLanguage.Text("Ввод текста", "Text input"), UiLanguage.Text("Тактильная отдача", "Haptics"),
        UiLanguage.Text("Управление и горячие клавиши", "Controls & shortcuts"), UiLanguage.Text("Системные настройки", "System"), UiLanguage.Text("О программе", "About")];
    static readonly string[] Glyphs = ["⌂", "◐", "✦", "▤", "≈", "✛", "⚙", "ⓘ"];
    static readonly string[] Details = [UiLanguage.Text("Экранная клавиатура и её состояние", "Your keyboard at a glance"), UiLanguage.Text("Стандартные и пользовательские темы", "Standard and custom themes"),
        UiLanguage.Text("Коллекция игровых оформлений", "Game-inspired keyboard designs"), UiLanguage.Text("Предпросмотр, читаемость и приватность", "Preview, readability and privacy"), UiLanguage.Text("Профили импульсов и проверка приводов", "Pulse profiles and actuator tests"),
        UiLanguage.Text("Native HID, задние кнопки и резервное сочетание", "Native HID, rear buttons and fallback hotkey"), UiLanguage.Text("Запуск Windows и поведение панели", "Windows startup and overlay behavior"), UiLanguage.Text("Версия, совместимость и лицензия", "Version, compatibility and license")];

    internal ControlCenter(MainWindow keyboard, Action restart, bool capture = false)
    {
        this.keyboard = keyboard;
        this.restart = restart;
        this.capture = capture;
        Title = UiLanguage.Text("Deck Keyboard · Центр управления", "Deck Keyboard · Control Center");
        var area = SystemParameters.WorkArea;
        Width = capture ? 1080 : Math.Min(1160, area.Width);
        Height = capture ? 710 : Math.Min(735, area.Height);
        MinWidth = Math.Min(660, area.Width);
        MinHeight = Math.Min(460, area.Height);
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = KeyboardTheme.Brush("#09182A");
        FontFamily = new FontFamily("Segoe UI");
        FontSize = 15;
        Foreground = ShellPalette.Ink;
        Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("/DeckKeyboard;component/ShellStyles.xaml", UriKind.Relative) });
        var root = new Grid { Background = new LinearGradientBrush(Color.FromRgb(8, 20, 35), Color.FromRgb(23, 48, 73), 30) };
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(224) });
        root.ColumnDefinitions.Add(new ColumnDefinition());
        Content = root;

        var side = new DockPanel { Background = KeyboardTheme.Brush("#0B1C2E") };
        root.Children.Add(side);
        var brand = new StackPanel { Margin = new Thickness(20, 22, 16, 16) };
        brand.Children.Add(Text("▦   DECK KEYBOARD", 16, ShellPalette.Accent, true));
        brand.Children.Add(Text(UiLanguage.Text("Центр управления", "Control Center"), 12, ShellPalette.Muted));
        DockPanel.SetDock(brand, Dock.Top);
        side.Children.Add(brand);
        var footer = Text("3.1  /  WINDOWS", 11, ShellPalette.Muted, true);
        footer.Margin = new Thickness(20, 8, 16, 16);
        DockPanel.SetDock(footer, Dock.Bottom);
        side.Children.Add(footer);
        var nav = new StackPanel { Margin = new Thickness(10, 0, 7, 0) };
        side.Children.Add(new ScrollViewer { Content = nav, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false });
        for (int i = 0; i < Names.Length; i++)
        {
            int index = i;
            var caption = new DockPanel();
            var glyph = Text(Glyphs[i], 20, ShellPalette.Accent, true);
            glyph.Width = 29;
            caption.Children.Add(glyph);
            caption.Children.Add(Text(Names[i], 14, bold: true));
            var button = new Button { Content = caption, HorizontalContentAlignment = HorizontalAlignment.Stretch, MinHeight = 46 };
            button.Click += (_, _) => ShowPage(index);
            navigation.Add(button);
            nav.Children.Add(button);
        }

        var right = new DockPanel { Margin = new Thickness(24, 17, 22, 13) };
        Grid.SetColumn(right, 1);
        root.Children.Add(right);
        var header = new StackPanel { Margin = new Thickness(0, 1, 0, 10) };
        header.Children.Add(Text(UiLanguage.Text("DECK KEYBOARD   /   НАСТРОЙКИ", "DECK KEYBOARD   /   SETTINGS"), 11, ShellPalette.Accent, true));
        header.Children.Add(pageTitle);
        DockPanel.SetDock(header, Dock.Top);
        right.Children.Add(header);
        var hints = Text(UiLanguage.Text("Крестовина / стик — фокус    A — выбрать    B — назад    LB / RB — разделы", "D-pad / stick: focus    A: select    B: back    LB / RB: sections"), 11, ShellPalette.Muted);
        hints.Margin = new Thickness(0, 10, 0, 0);
        DockPanel.SetDock(hints, Dock.Bottom);
        right.Children.Add(hints);
        right.Children.Add(scroll);
        pad.Tick += (_, _) => HandleController();
        Activated += (_, _) => { padReady = false; if (!capture) pad.Start(); };
        Deactivated += (_, _) => pad.Stop();
        Closed += (_, _) => pad.Stop();
        ShowPage(0);
    }
}
