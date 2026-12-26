using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace DeckKeyboard;

internal sealed class HapticsWindow : Window
{
    internal HapticsWindow(MainWindow keyboard)
    {
        Title = "Тактильная отдача · Deck Keyboard";
        SizeToContent = SizeToContent.Height;
        Width = 480;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        var panel = new StackPanel { Margin = new Thickness(22) };
        Content = panel;
        var settings = SettingsStore.Load();
        var enabled = new CheckBox { Content = "Вибрация при нажатии", IsChecked = settings.HapticsEnabled };
        var strong = new CheckBox { Content = "Усилить Enter, Backspace и пробел", IsChecked = settings.HapticsStrong, Margin = new Thickness(0, 9, 0, 4) };
        panel.Children.Add(enabled);
        panel.Children.Add(strong);
        var intensity = AddSlider(panel, "Интенсивность", 0, 100, settings.HapticsIntensity, "%");
        var duration = AddSlider(panel, "Импульс", 5, 80, settings.HapticsDuration, " мс");
        var status = new TextBlock { Text = "Проверка интерфейса…", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 12, 0, 12) };
        panel.Children.Add(status);
        var actions = new WrapPanel();
        panel.Children.Add(actions);
        void Read(Settings draft)
        {
            draft.HapticsEnabled = enabled.IsChecked == true;
            draft.HapticsIntensity = (int)intensity.Value;
            draft.HapticsDuration = (int)duration.Value;
            draft.HapticsStrong = strong.IsChecked == true;
        }
        var test = new Button { Content = "Проверить вибрацию", Padding = new Thickness(8, 4, 8, 4) };
        actions.Children.Add(test);
        test.Click += (_, _) =>
        {
            var draft = new Settings();
            Read(draft);
            draft.UseNativeHid = settings.UseNativeHid;
            keyboard.Feedback.Pulse(draft, test: true,
                result: text => Dispatcher.BeginInvoke(() => status.Text = text));
        };
        var save = new Button { Content = "Сохранить", Margin = new Thickness(8, 0, 0, 0), Padding = new Thickness(8, 4, 8, 4) };
        actions.Children.Add(save);
        save.Click += (_, _) =>
        {
            try
            {
                var current = SettingsStore.Load();
                Read(current);
                SettingsStore.Save(current);
                keyboard.Feedback.Cancel();
                keyboard.ApplySettings();
                Close();
            }
            catch (Exception e) when (e is System.IO.IOException or UnauthorizedAccessException)
            { status.Text = e.Message; }
        };
        Loaded += async (_, _) => status.Text = await Task.Run(() => Haptics.Probe(settings.UseNativeHid));
    }

    static Slider AddSlider(Panel panel, string label, int min, int max, int value, string suffix)
    {
        var title = new TextBlock { Margin = new Thickness(0, 10, 0, 2) };
        var slider = new Slider { Minimum = min, Maximum = max, Value = Math.Clamp(value, min, max),
            TickFrequency = 1, IsSnapToTickEnabled = true, SmallChange = 1 };
        void Update() => title.Text = $"{label}: {slider.Value:0}{suffix}";
        slider.ValueChanged += (_, _) => Update();
        Update();
        panel.Children.Add(title);
        panel.Children.Add(slider);
        return slider;
    }
}
