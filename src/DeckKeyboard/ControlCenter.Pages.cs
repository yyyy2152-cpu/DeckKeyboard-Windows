using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace DeckKeyboard;

internal sealed partial class ControlCenter
{
    static TextBlock Text(string text, double size, Brush? color = null, bool bold = false) => new()
    {
        Text = text, FontSize = size, Foreground = color ?? ShellPalette.Ink, TextWrapping = TextWrapping.Wrap,
        FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal, VerticalAlignment = VerticalAlignment.Center
    };

    static StackPanel Card(Panel page, string title, string? detail = null)
    {
        var row = new StackPanel();
        page.Children.Add(new Border
        {
            Child = row, Background = KeyboardTheme.Brush("#11263D"), CornerRadius = new CornerRadius(14),
            BorderBrush = KeyboardTheme.Brush("#294C69"), BorderThickness = new Thickness(1),
            Padding = new Thickness(15, 11, 15, 11), Margin = new Thickness(0, 0, 3, 10)
        });
        row.Children.Add(Text(title, 18, bold: true));
        if (detail != null) row.Children.Add(Text(detail, 13, ShellPalette.Muted));
        return row;
    }

    static Button ActionButton(Panel panel, string title, Action run)
    {
        var button = new Button { Content = title, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 6, 8, 3) };
        button.Click += (_, _) =>
        {
            try { run(); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception or System.Runtime.InteropServices.COMException)
            { MessageBox.Show(e.Message, "Deck Keyboard"); }
        };
        panel.Children.Add(button);
        return button;
    }

    internal void ShowPage(int index)
    {
        if (pageIndex == index) return;
        pageIndex = index;
        pageTitle.Text = Names[index];
        for (int i = 0; i < navigation.Count; i++)
        {
            navigation[i].Background = KeyboardTheme.Brush(i == index ? "#204560" : "#101F32");
            navigation[i].BorderBrush = i == index ? ShellPalette.Accent : KeyboardTheme.Brush("#203752");
        }
        var body = new StackPanel();
        var detail = Text(Details[index], 14, ShellPalette.Muted);
        detail.Margin = new Thickness(0, 0, 0, 10);
        body.Children.Add(detail);
        switch (index)
        {
            case 0: Home(body); break;
            case 1: case 2: Card(body, UiLanguage.Text("Коллекция Deck", "Deck collection")).Children.Add(new ThemeWindow(keyboard, index == 2, capture)); break;
            case 3: Card(body, UiLanguage.Text("Предпросмотр текста", "Text preview")).Children.Add(new PreviewSettingsWindow(keyboard)); break;
            case 4: Card(body, UiLanguage.Text("Отдача трекпадов", "Trackpad feedback")).Children.Add(new HapticsWindow(keyboard, capture)); break;
            case 5: Controls(body); break;
            case 6: SystemPage(body); break;
            case 7: About(body); break;
        }
        scroll.Content = body;
        scroll.ScrollToTop();
        if (!capture && SystemParameters.ClientAreaAnimation)
            body.BeginAnimation(OpacityProperty, new DoubleAnimation(.55, 1, TimeSpan.FromMilliseconds(150)));
    }

    void Home(Panel body)
    {
        var cfg = capture ? new Settings { UseNativeHid = true } : SettingsStore.Load();
        var hero = Card(body, UiLanguage.Text("Ваш Deck. Ваши клавиши.", "Your Deck. Your Keys."), UiLanguage.Text("Экранная клавиатура для Steam Deck OLED.", "On-screen keyboard for Steam Deck OLED."));
        hero.Children.Add(new Image { Source = ThemeThumbnail.Render(capture ? KeyboardTheme.BuiltIns[1] : ThemeStore.Load().Current), Height = 139,
            Margin = new Thickness(0, 13, 0, 10), Stretch = Stretch.Uniform });
        var fast = new WrapPanel();
        hero.Children.Add(fast);
        ActionButton(fast, UiLanguage.Text("Ввод текста", "Text input"), () => ShowPage(3));
        ActionButton(fast, UiLanguage.Text("Игровые темы", "Game themes"), () => ShowPage(2));
        ActionButton(fast, UiLanguage.Text("Проверить отдачу", "Test haptics"), () => ShowPage(4));
        Card(body, UiLanguage.Text("Способы вызова", "Open the keyboard"), (cfg.UseNativeHid ? UiLanguage.Text("Native HID активирован", "Native HID enabled") : UiLanguage.Text("Режим Steam Input", "Steam Input mode")) + $"{UiLanguage.Text(" · резерв: ", " · fallback: ")}{cfg.Hotkey}.");
        Card(body, UiLanguage.Text("Предпросмотр текста", "Text preview"), cfg.PreviewEnabled ? UiLanguage.Text("Включён.", "Enabled.") :
            UiLanguage.Text("Включите в разделе «Ввод текста» или кнопкой с глазом на клавиатуре.", "Enable it in Text input or use the eye button on the keyboard."));
    }

    static void About(Panel body)
    {
        Card(body, "Deck Keyboard 3.1.0-beta", UiLanguage.Text("Автономная экранная клавиатура · Windows 10 x64", "Standalone on-screen keyboard · Windows 10 x64"));
        Card(body, UiLanguage.Text("Проверенная платформа", "Verified platform"), UiLanguage.Text("Steam Deck OLED. Native HID доступен при закрытом Steam. SteamOS и Linux не поддерживаются.", "Steam Deck OLED. Native HID works with Steam closed. SteamOS and Linux are unsupported."));
        Card(body, UiLanguage.Text("Код под лицензией MIT", "MIT-licensed code"), UiLanguage.Text("Независимый проект, не связанный с Valve или Microsoft.", "Independent project, unaffiliated with Valve or Microsoft."));
        Card(body, UiLanguage.Text("Документация", "Documentation"), "github.com/yyyy2152-cpu/DeckKeyboard");
    }
}
