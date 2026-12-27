using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace DeckKeyboard;

internal sealed class HapticsWindow : UserControl
{
    internal HapticsWindow(MainWindow keyboard, bool capture = false)
    {
        var panel = new StackPanel { Margin = new Thickness(0) };
        Content = panel;
        var settings = capture ? new Settings { HapticsEnabled = true, HapticsProfile = "Standard", HapticsSide = HapticSide.Both, HapticsIntensity = 55, HapticsDuration = 22 } : SettingsStore.Load();
        var enabled = new CheckBox { Content = UiLanguage.Text("Вибрация при нажатии", "Haptics on keypress"), IsChecked = settings.HapticsEnabled };
        var strong = new CheckBox { Content = UiLanguage.Text("Усилить Enter, Backspace и пробел", "Stronger feedback for Enter, Backspace and Space"), IsChecked = settings.HapticsStrong, Margin = new Thickness(0, 9, 0, 4) };
        var nav = new CheckBox { Content = UiLanguage.Text("Импульс при навигации контроллером", "Feedback while navigating with a controller"), IsChecked = settings.HapticsNavigation };
        var sides = new ComboBox { Margin = new Thickness(0, 5, 0, 8), ItemsSource = new[] { UiLanguage.Text("Левый привод", "Left actuator"), UiLanguage.Text("Правый привод", "Right actuator"), UiLanguage.Text("Оба привода", "Both actuators") },
            SelectedIndex = Enum.IsDefined(settings.HapticsSide) ? (int)settings.HapticsSide : 1 };
        var profiles = new ComboBox { Margin = new Thickness(0, 5, 0, 8), ItemsSource = new[] { UiLanguage.Text("Мягкий", "Soft"), UiLanguage.Text("Стандартный", "Standard"), UiLanguage.Text("Сильный", "Strong"), UiLanguage.Text("Пользовательский", "Custom") } };
        string[] profileIds = ["Soft", "Standard", "Strong", "Custom"];
        profiles.SelectedIndex = Math.Max(0, Array.IndexOf(profileIds, settings.HapticsProfile) is int index && index >= 0 ? index : 3);
        panel.Children.Add(new TextBlock { Text = UiLanguage.Text("Профиль", "Profile") });
        panel.Children.Add(profiles);
        panel.Children.Add(enabled);
        panel.Children.Add(nav);
        panel.Children.Add(sides);
        panel.Children.Add(strong);
        var intensity = AddSlider(panel, UiLanguage.Text("Интенсивность", "Intensity"), 0, 100, settings.HapticsIntensity, "%");
        var duration = AddSlider(panel, UiLanguage.Text("Импульс", "Pulse duration"), 5, 80, settings.HapticsDuration, UiLanguage.Text(" мс", " ms"));
        bool presetChange = false;
        profiles.SelectionChanged += (_, _) =>
        {
            if (profiles.SelectedIndex is < 0 or > 2) return;
            presetChange = true;
            (intensity.Value, duration.Value) = profiles.SelectedIndex switch
            {
                0 => (30, 12), 1 => (55, 22), _ => (85, 32)
            };
            presetChange = false;
        };
        intensity.ValueChanged += (_, _) => { if (!presetChange) profiles.SelectedIndex = 3; };
        duration.ValueChanged += (_, _) => { if (!presetChange) profiles.SelectedIndex = 3; };
        var status = new TextBlock { Text = UiLanguage.Text("Проверка интерфейса…", "Checking HID access…"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 12, 0, 12) };
        panel.Children.Add(status);
        var actions = new WrapPanel();
        panel.Children.Add(actions);
        void Read(Settings draft)
        {
            draft.HapticsEnabled = enabled.IsChecked == true;
            draft.HapticsIntensity = (int)intensity.Value;
            draft.HapticsDuration = (int)duration.Value;
            draft.HapticsStrong = strong.IsChecked == true;
            draft.HapticsNavigation = nav.IsChecked == true;
            draft.HapticsSide = (HapticSide)sides.SelectedIndex;
            draft.HapticsProfile = profileIds[profiles.SelectedIndex];
        }
        foreach (var (side, label) in new[] { (HapticSide.Left, UiLanguage.Text("Проверить левый", "Test left")), (HapticSide.Right, UiLanguage.Text("Проверить правый", "Test right")), (HapticSide.Both, UiLanguage.Text("Проверить оба", "Test both")) })
        {
            var test = new Button { Content = label, Margin = new Thickness(0, 0, 6, 6), Padding = new Thickness(6, 4, 6, 4) };
            actions.Children.Add(test);
            test.Click += (_, _) =>
            {
                var draft = new Settings();
                Read(draft);
                keyboard.Feedback.Pulse(draft, test: true, side: side,
                    result: text => Dispatcher.BeginInvoke(() => status.Text = text));
            };
        }
        var save = new Button { Content = UiLanguage.Text("Сохранить", "Save"), Margin = new Thickness(8, 0, 0, 0), Padding = new Thickness(8, 4, 8, 4) };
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
                status.Text = UiLanguage.Text("Настройки сохранены.", "Settings saved.");
            }
            catch (Exception e) when (e is System.IO.IOException or UnauthorizedAccessException)
            { status.Text = e.Message; }
        };
        if (!capture) Loaded += async (_, _) => status.Text = await Task.Run(Haptics.Probe);
        else status.Text = "Select an actuator to test feedback.";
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
