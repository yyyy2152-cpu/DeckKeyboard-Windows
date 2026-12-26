using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace DeckKeyboard;

internal sealed class HidSettingsWindow : Window
{
    readonly ComboBox mode = new() { Margin = new Thickness(0, 5, 0, 14) };
    readonly TextBlock status = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 12, 0, 12) };
    readonly CheckBox[] keys;
    readonly Border[] lamps;
    readonly CancellationTokenSource stop = new();
    static readonly string[] Names = ["L4", "L5", "R4", "R5"];
    static readonly Brush Idle = new SolidColorBrush(Color.FromRgb(51, 59, 78));
    static readonly Brush Pressed = new SolidColorBrush(Color.FromRgb(40, 115, 150));

    internal HidSettingsWindow()
    {
        Title = "Физические кнопки · Deck Keyboard";
        Width = 500;
        SizeToContent = SizeToContent.Height;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        var settings = SettingsStore.Load();
        var body = new StackPanel { Margin = new Thickness(20) };
        Content = body;
        body.Children.Add(new TextBlock { Text = "Как вызывать клавиатуру", FontWeight = FontWeights.SemiBold });
        mode.Items.Add("Steam Input / Ctrl+Alt+K");
        mode.Items.Add("Native HID");
        mode.SelectedIndex = settings.UseNativeHid ? 1 : 0;
        body.Children.Add(mode);
        body.Children.Add(new TextBlock { Text = "Задняя сторона Steam Deck · отметьте кнопки комбинации", TextWrapping = TextWrapping.Wrap });
        var rear = new Grid { Margin = new Thickness(0, 9, 0, 0) };
        rear.ColumnDefinitions.Add(new ColumnDefinition());
        rear.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(65) });
        rear.ColumnDefinitions.Add(new ColumnDefinition());
        var left = new StackPanel();
        var right = new StackPanel();
        Grid.SetColumn(right, 2);
        rear.Children.Add(left);
        rear.Children.Add(right);
        var middle = new TextBlock { Text = "DECK", VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
        Grid.SetColumn(middle, 1);
        rear.Children.Add(middle);
        keys = new CheckBox[4];
        lamps = new Border[4];
        for (int i = 0; i < 4; i++)
        {
            keys[i] = new CheckBox { Content = Names[i], Foreground = Brushes.White, IsChecked = (settings.NativeHidChord & (1 << i)) != 0 };
            lamps[i] = new Border { Background = Idle, Child = keys[i], CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12, 9, 12, 9), Margin = new Thickness(3) };
        }
        // View from the rear: physical right appears on the viewer's left.
        right.Children.Add(lamps[0]); right.Children.Add(lamps[1]);
        left.Children.Add(lamps[2]); left.Children.Add(lamps[3]);
        body.Children.Add(rear);
        body.Children.Add(status);
        var actions = new WrapPanel();
        body.Children.Add(actions);
        Add(actions, "Стандартная", () =>
        {
            for (int i = 0; i < 4; i++) keys[i].IsChecked = (DeckHid.DefaultChord & (1 << i)) != 0;
        });
        Add(actions, "Сохранить", () =>
        {
            int mask = Enumerable.Range(0, 4).Where(i => keys[i].IsChecked == true).Sum(i => 1 << i);
            if (mask == 0) { status.Text = "Выберите хотя бы одну кнопку."; return; }
            var latest = SettingsStore.Load();
            latest.UseNativeHid = mode.SelectedIndex == 1;
            latest.NativeHidChord = mask;
            try { SettingsStore.Save(latest); Close(); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { status.Text = e.Message; }
        });
        Loaded += async (_, _) => await Diagnose();
        Closed += (_, _) => stop.Cancel();
    }

    static void Add(Panel row, string label, Action click)
    {
        var button = new Button { Content = label, Margin = new Thickness(0, 0, 8, 0), Padding = new Thickness(10, 5, 10, 5) };
        button.Click += (_, _) => click();
        row.Children.Add(button);
    }

    void Paint(int mask, string description)
    {
        for (int i = 0; i < lamps.Length; i++) lamps[i].Background = (mask & (1 << i)) != 0 ? Pressed : Idle;
        status.Text = description;
    }

    async Task Diagnose()
    {
        var token = stop.Token;
        try
        {
            while (!token.IsCancellationRequested)
            {
                if (DeckHid.SteamRunning())
                    Paint(0, "Steam запущен. Для проверки физических кнопок полностью закройте Steam. Ctrl+Alt+K остаётся доступным.");
                else
                {
                    using var session = CancellationTokenSource.CreateLinkedTokenSource(token);
                    var watch = MainWindow.WaitForSteam(session);
                    try
                    {
                        await Task.Run(() => DeckHid.Read(session.Token, mask => Dispatcher.BeginInvoke(() =>
                        {
                            if (!session.IsCancellationRequested)
                                Paint(mask, mask == 0 ? "HID подключён. Нажмите заднюю кнопку."
                                    : "Нажаты: " + string.Join(" + ", Names.Where((_, i) => (mask & (1 << i)) != 0)));
                        })), session.Token);
                    }
                    catch (IOException e) { Paint(0, e.Message); }
                    catch (UnauthorizedAccessException) { Paint(0, "Доступ к HID закрыт."); }
                    catch (OperationCanceledException) when (!token.IsCancellationRequested) { }
                    finally { session.Cancel(); await watch; }
                }
                await Task.Delay(2500, token);
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        finally { stop.Dispose(); }
    }
}
