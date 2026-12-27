using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace DeckKeyboard;

internal sealed partial class ControlCenter
{
    uint? slot;
    ushort last, lastDirection;
    long nextDirection;
    bool padReady;

    void Controls(Panel body)
    {
        var hot = Card(body, UiLanguage.Text("Глобальное сочетание", "Global shortcut"), UiLanguage.Text("Нажмите «Назначить», затем нужное сочетание. Esc отменяет захват.", "Select Assign, then press a shortcut. Esc cancels."));
        var button = ActionButton(hot, (capture ? "Ctrl+Alt+K" : SettingsStore.Load().Hotkey) + UiLanguage.Text("   ·   Назначить", "   ·   Assign"), () => { });
        var status = Text("", 13, ShellPalette.Muted);
        hot.Children.Add(status);
        bool recording = false;
        void Reset()
        {
            recording = false;
            button.Content = (capture ? "Ctrl+Alt+K" : SettingsStore.Load().Hotkey) + UiLanguage.Text("   ·   Назначить", "   ·   Assign");
        }
        button.Click += (_, _) => { recording = true; button.Focus(); button.Content = UiLanguage.Text("Нажмите сочетание…", "Press a shortcut…"); };
        button.LostKeyboardFocus += (_, _) => Reset();
        button.PreviewKeyDown += (_, e) =>
        {
            if (!recording) return;
            e.Handled = true;
            var key = e.Key == Key.System ? e.SystemKey : e.Key;
            if (key == Key.Escape) { Reset(); return; }
            if (key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin) return;
            var parts = new List<string>();
            foreach (var (flag, name) in new[] { (ModifierKeys.Control, "Ctrl"), (ModifierKeys.Alt, "Alt"), (ModifierKeys.Shift, "Shift"), (ModifierKeys.Windows, "Win") })
                if ((Keyboard.Modifiers & flag) != 0) parts.Add(name);
            if (parts.Count == 0) return;
            parts.Add(key.ToString());
            var cfg = SettingsStore.Load();
            var prior = cfg.Hotkey;
            cfg.Hotkey = string.Join("+", parts);
            try
            {
                SettingsStore.Save(cfg);
                keyboard.ApplySettings();
                if (!keyboard.RegisterConfiguredHotkey())
                {
                    cfg.Hotkey = prior;
                    SettingsStore.Save(cfg);
                    keyboard.ApplySettings();
                    keyboard.RegisterConfiguredHotkey();
                    status.Text = UiLanguage.Text("Сочетание занято. Сохранено прежнее назначение.", "Shortcut unavailable. The previous binding was restored.");
                }
                else status.Text = UiLanguage.Text("Сочетание сохранено.", "Shortcut saved.");
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { status.Text = error.Message; }
            Reset();
        };
        Card(body, UiLanguage.Text("Физические кнопки", "Physical buttons"), UiLanguage.Text("Отметьте задние кнопки. Схема показывает физические нажатия.", "Select the rear buttons. The diagram highlights physical presses."))
            .Children.Add(new HidSettingsWindow(keyboard, capture));
    }

    void SystemPage(Panel body)
    {
        var current = SettingsStore.Load();
        var launch = Card(body, UiLanguage.Text("Запуск", "Startup"), UiLanguage.Text("При входе в Windows приложение остаётся в фоне.", "At Windows sign-in, the app starts in the background."));
        bool startup = false;
        try { startup = StartupShortcut.Enabled; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Runtime.InteropServices.COMException) { }
        var box = new CheckBox { Content = UiLanguage.Text("Запускать при входе в Windows", "Start at Windows sign-in"), IsChecked = startup };
        launch.Children.Add(box);
        var info = Text("", 13, ShellPalette.Muted);
        launch.Children.Add(info);
        void ChangeStartup(bool enabled)
        {
            if (capture) return;
            try { StartupShortcut.SetEnabled(enabled); info.Text = enabled ? UiLanguage.Text("Автозапуск включён.", "Startup enabled.") : UiLanguage.Text("Автозапуск отключён.", "Startup disabled."); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Runtime.InteropServices.COMException)
            { info.Text = e.Message; }
        }
        box.Checked += (_, _) => ChangeStartup(true);
        box.Unchecked += (_, _) => ChangeStartup(false);
        var panel = Card(body, UiLanguage.Text("Панель клавиатуры", "Keyboard overlay"));
        var top = new CheckBox { Content = UiLanguage.Text("Поверх остальных окон", "Keep above other windows"), IsChecked = current.AlwaysOnTop };
        panel.Children.Add(top);
        var height = new Slider { Minimum = 35, Maximum = 42, Value = Math.Clamp(current.HeightPercent, 35, 42), IsSnapToTickEnabled = true, TickFrequency = 1 };
        var heightLabel = Text($"Высота панели · {height.Value:0}%", 14, ShellPalette.Muted);
        height.ValueChanged += (_, _) => heightLabel.Text = $"Высота панели · {height.Value:0}%";
        panel.Children.Add(heightLabel);
        panel.Children.Add(height);
        var status = Text("", 13, ShellPalette.Muted);
        panel.Children.Add(status);
        ActionButton(panel, UiLanguage.Text("Сохранить", "Save"), () =>
        {
            var cfg = SettingsStore.Load();
            cfg.AlwaysOnTop = top.IsChecked == true;
            cfg.HeightPercent = height.Value;
            SettingsStore.Save(cfg);
            keyboard.ApplySettings();
            status.Text = UiLanguage.Text("Настройки сохранены.", "Settings saved.");
        });
        ActionButton(Card(body, UiLanguage.Text("Обслуживание", "Maintenance")), UiLanguage.Text("Перезапустить программу", "Restart Deck Keyboard"), restart);
    }

    void HandleController()
    {
        short x = 0, y = 0;
        if (!keyboard.TryGetSettingsPad(out ushort buttons) && !Native.ReadPad(ref slot, out buttons, out x, out y))
        { padReady = false; return; }
        if (!padReady)
        {
            padReady = buttons == 0 && Math.Abs((int)x) < 12000 && Math.Abs((int)y) < 12000;
            last = lastDirection = 0;
            return;
        }
        ushort pressed = (ushort)(buttons & ~last);
        last = buttons;
        if ((pressed & 0x2000) != 0)
        {
            if (Keyboard.FocusedElement is ComboBox { IsDropDownOpen: true } combo) combo.IsDropDownOpen = false;
            else if (pageIndex != 0) { ShowPage(0); navigation[0].Focus(); }
            else Close();
            return;
        }
        if ((pressed & 0x0300) != 0)
        {
            ShowPage((pageIndex + ((pressed & 0x0100) != 0 ? 7 : 1)) % 8);
            navigation[pageIndex].Focus();
            return;
        }
        if (Keyboard.FocusedElement is not FrameworkElement item || (!IsKeyboardFocusWithin && item is not ComboBoxItem))
        { navigation[pageIndex].Focus(); return; }
        ushort direction = (ushort)(buttons & 15);
        if (direction == 0 && Math.Max(Math.Abs((int)x), Math.Abs((int)y)) > 16000)
            direction = Math.Abs((int)x) >= Math.Abs((int)y) ? (ushort)(x > 0 ? 8 : 4) : (ushort)(y > 0 ? 1 : 2);
        long now = Environment.TickCount64;
        if (direction != 0 && (direction != lastDirection || now >= nextDirection))
        {
            nextDirection = now + (direction == lastDirection ? 100 : 280);
            if (item is Slider slider && (direction & 12) != 0) slider.Value += (direction & 8) != 0 ? slider.SmallChange : -slider.SmallChange;
            else if (item is ComboBox { IsDropDownOpen: true } select && select.Items.Count > 0 && (direction & 3) != 0)
                select.SelectedIndex = Math.Clamp(select.SelectedIndex + ((direction & 2) != 0 ? 1 : -1), 0, select.Items.Count - 1);
            else item.MoveFocus(new TraversalRequest((direction & 1) != 0 ? FocusNavigationDirection.Up :
                (direction & 2) != 0 ? FocusNavigationDirection.Down : (direction & 4) != 0 ? FocusNavigationDirection.Left : FocusNavigationDirection.Right));
        }
        lastDirection = direction;
        if ((pressed & 0x1000) == 0) return;
        switch (item)
        {
            case Button button: button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); break;
            case CheckBox check: check.IsChecked = check.IsChecked != true; break;
            case ComboBox select: select.IsDropDownOpen = !select.IsDropDownOpen; break;
            case ComboBoxItem option when ItemsControl.ItemsControlFromItemContainer(option) is ComboBox owner:
                owner.SelectedItem = owner.ItemContainerGenerator.ItemFromContainer(option);
                owner.IsDropDownOpen = false;
                owner.Focus();
                break;
            case Expander expander: expander.IsExpanded = !expander.IsExpanded; break;
        }
    }
}
