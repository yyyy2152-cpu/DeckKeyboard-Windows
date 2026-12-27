using System;
using System.Windows;
using System.Windows.Controls;

namespace DeckKeyboard;

internal sealed class PreviewSettingsWindow : UserControl
{
    internal PreviewSettingsWindow(MainWindow keyboard)
    {
        var settings = SettingsStore.Load();
        var panel = new StackPanel { Margin = new Thickness(0) };
        Content = panel;
        var enabled = AddCheck(UiLanguage.Text("Предпросмотр текста", "Text preview"), settings.PreviewEnabled);
        var lower = AddCheck(UiLanguage.Text("Расположить под клавишами", "Place below the keys"), settings.PreviewBottom);
        var clear = AddCheck(UiLanguage.Text("Очищать при скрытии клавиатуры", "Clear when the keyboard closes"), settings.PreviewClearOnHide);
        var privacy = AddCheck(UiLanguage.Text("Приватный режим", "Private mode"), settings.PreviewPrivate);
        var font = AddSlider(UiLanguage.Text("Размер шрифта", "Font size"), 11, 24, settings.PreviewFontSize);
        var opacity = AddSlider(UiLanguage.Text("Непрозрачность фона (%)", "Background opacity (%)"), 25, 100,
            double.IsFinite(settings.PreviewOpacity) ? settings.PreviewOpacity * 100 : 88);
        panel.Children.Add(new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 8),
            Text = UiLanguage.Text("Предпросмотр хранится в памяти. Стандартные поля паролей скрываются автоматически. Для браузеров и нестандартных полей включайте приватный режим вручную.", "The preview stays in memory. Standard password fields are detected automatically. Use private mode for browsers and custom password fields.") });
        var sample = new TextBlock { Text = UiLanguage.Text("Ваш текст появится здесь  ▏", "Your text will appear here  ▏"), Padding = new Thickness(12),
            Margin = new Thickness(0, 4, 0, 12) };
        panel.Children.Add(sample);
        void RefreshSample()
        {
            sample.FontSize = font.Value;
            sample.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(10, 25, 45))
            { Opacity = opacity.Value / 100 };
            sample.Text = privacy.IsChecked == true ? UiLanguage.Text("Приватный режим", "Private mode") : UiLanguage.Text("Deck Keyboard · Привет! 123 ▏", "Hello, Steam Deck! ▏");
            sample.Visibility = Visibility.Visible;
            if (enabled.IsChecked != true) sample.Text = UiLanguage.Text("Пример панели · включите предпросмотр для показа на клавиатуре.", "Sample panel · enable text preview to show it on the keyboard.");
        }
        foreach (var toggle in new[] { enabled, privacy })
        {
            toggle.Checked += (_, _) => RefreshSample();
            toggle.Unchecked += (_, _) => RefreshSample();
        }
        font.ValueChanged += (_, _) => RefreshSample();
        opacity.ValueChanged += (_, _) => RefreshSample();
        RefreshSample();
        var save = new Button { Content = UiLanguage.Text("Сохранить", "Save"), Padding = new Thickness(8, 5, 8, 5) };
        panel.Children.Add(save);
        enabled.Checked += (_, _) => save.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        enabled.Unchecked += (_, _) => save.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        save.Click += (_, _) =>
        {
            var latest = SettingsStore.Load();
            latest.PreviewEnabled = enabled.IsChecked == true;
            latest.PreviewBottom = lower.IsChecked == true;
            latest.PreviewClearOnHide = clear.IsChecked == true;
            latest.PreviewPrivate = privacy.IsChecked == true;
            latest.PreviewFontSize = (int)font.Value;
            latest.PreviewOpacity = opacity.Value / 100;
            try { SettingsStore.Save(latest); keyboard.ApplySettings(); save.Content = UiLanguage.Text("Сохранено", "Saved"); }
            catch (Exception e) when (e is System.IO.IOException or UnauthorizedAccessException)
            { MessageBox.Show(e.Message, "Deck Keyboard"); }
        };

        CheckBox AddCheck(string caption, bool value)
        {
            var box = new CheckBox { Content = caption, IsChecked = value, Margin = new Thickness(0, 4, 0, 4) };
            panel.Children.Add(box);
            return box;
        }
        Slider AddSlider(string caption, int min, int max, double value)
        {
            var label = new TextBlock { Margin = new Thickness(0, 8, 0, 2) };
            var slider = new Slider { Minimum = min, Maximum = max, Value = Math.Clamp(value, min, max),
                TickFrequency = 1, IsSnapToTickEnabled = true, SmallChange = 1 };
            label.Text = $"{caption}: {slider.Value:0}";
            slider.ValueChanged += (_, _) => label.Text = $"{caption}: {slider.Value:0}";
            panel.Children.Add(label);
            panel.Children.Add(slider);
            return slider;
        }
    }
}
