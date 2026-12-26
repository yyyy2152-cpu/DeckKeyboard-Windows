using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Microsoft.Win32;

namespace DeckKeyboard;

internal sealed class ThemeWindow : Window
{
    readonly MainWindow keyboard;
    readonly ComboBox selector = new() { MinWidth = 210, DisplayMemberPath = "Name" };
    readonly TextBox name = new();
    readonly TextBlock message = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 10, 0, 0) };
    readonly List<TextBox> colors = [];
    readonly List<Slider> sliders = [];
    readonly Border preview = new() { Padding = new Thickness(12), Margin = new Thickness(0, 12, 0, 10) };
    readonly Keycap[] samples =
    [
        new(new KeySpec("q", En: "qQ", Ru: "йЙ"), 0),
        new(new KeySpec("2", Color: 1, En: "2@", Ru: "2\""), 0),
        new(new KeySpec("SHIFT", Color: 2, En: "Shift", Ru: "Shift"), 0),
        new(new KeySpec("ENTER", Color: 3, En: "Enter", Ru: "Enter"), 0)
    ];
    ThemeConfig configuration = ThemeStore.Load();
    KeyboardTheme basis = KeyboardTheme.BuiltIns[1];
    KeyboardTheme? editing;
    bool filling;

    internal ThemeWindow(MainWindow keyboard)
    {
        this.keyboard = keyboard;
        Title = "Темы Deck Keyboard";
        Width = 580; Height = 670;
        MaxHeight = SystemParameters.WorkArea.Height;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        var body = new StackPanel { Margin = new Thickness(18) };
        Content = new ScrollViewer { Content = body, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        body.Children.Add(new TextBlock { Text = "Тема клавиатуры", FontSize = 20, FontWeight = FontWeights.SemiBold });
        var choose = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
        choose.Children.Add(selector);
        AddButton(choose, "Применить", ApplySelected);
        body.Children.Add(choose);
        var row = new UniformGrid { Rows = 1 };
        foreach (var cap in samples) row.Children.Add(cap);
        preview.Child = row;
        preview.Height = 75;
        body.Children.Add(preview);
        AddField(body, "Имя пользовательской темы", name);
        foreach (var title in new[] { "Фон", "Обычные клавиши", "Функциональные клавиши", "Символы", "Выбранная клавиша" })
        {
            var field = new TextBox { MaxLength = 7 };
            var group = new DockPanel();
            var pick = new Button { Content = "Цвет…", Margin = new Thickness(6, 0, 0, 0) };
            DockPanel.SetDock(pick, Dock.Right);
            group.Children.Add(pick);
            group.Children.Add(field);
            pick.Click += (_, _) =>
            {
                using var dialog = new System.Windows.Forms.ColorDialog { FullOpen = true };
                if (KeyboardTheme.IsHex(field.Text))
                    dialog.Color = System.Drawing.ColorTranslator.FromHtml(field.Text);
                if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                    field.Text = $"#{dialog.Color.R:X2}{dialog.Color.G:X2}{dialog.Color.B:X2}";
            };
            colors.Add(field);
            AddField(body, title, group);
            field.TextChanged += (_, _) => DrawPreview();
        }
        AddSlider(body, "Непрозрачность", .35, 1, .01);
        AddSlider(body, "Скругление", 0, 24, 1);
        AddSlider(body, "Тень", 0, 1, .05);
        AddSlider(body, "Свечение", 0, 1, .05);
        var actions = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
        AddButton(actions, "Сохранить и применить", SaveDraft);
        AddButton(actions, "Создать копию", () => { editing = null; name.Text = UniqueName("Моя тема"); name.Focus(); });
        AddButton(actions, "Удалить", Delete);
        AddButton(actions, "Импорт JSON", Import);
        AddButton(actions, "Экспорт JSON", Export);
        body.Children.Add(actions);
        body.Children.Add(message);
        selector.SelectionChanged += (_, _) =>
        {
            if (selector.SelectedItem is KeyboardTheme selected)
                LoadDraft(selected, configuration.Custom.Contains(selected) ? selected : null);
        };
        Rebind(configuration.Current);
    }

    void Rebind(KeyboardTheme selected)
    {
        selector.ItemsSource = configuration.All.ToArray();
        selector.SelectedItem = selected;
    }

    static void AddButton(Panel panel, string text, Action action)
    {
        var button = new Button { Content = text, Padding = new Thickness(8, 4, 8, 4), Margin = new Thickness(4) };
        button.Click += (_, _) => action();
        panel.Children.Add(button);
    }

    static void AddField(Panel panel, string title, FrameworkElement field)
    {
        var grid = new Grid { Margin = new Thickness(0, 3, 0, 3) };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(185) });
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        grid.Children.Add(new TextBlock { Text = title, VerticalAlignment = VerticalAlignment.Center });
        Grid.SetColumn(field, 1);
        grid.Children.Add(field);
        panel.Children.Add(grid);
    }

    void AddSlider(Panel panel, string title, double min, double max, double step)
    {
        var line = new DockPanel();
        var value = new TextBlock { Width = 46, Margin = new Thickness(6, 0, 0, 0) };
        DockPanel.SetDock(value, Dock.Right);
        line.Children.Add(value);
        var slider = new Slider { Minimum = min, Maximum = max, TickFrequency = step, IsSnapToTickEnabled = true };
        line.Children.Add(slider);
        sliders.Add(slider);
        slider.ValueChanged += (_, _) => { value.Text = slider.Value.ToString("0.##"); DrawPreview(); };
        value.Text = slider.Value.ToString("0.##");
        AddField(panel, title, line);
    }

    void LoadDraft(KeyboardTheme theme, KeyboardTheme? saved)
    {
        filling = true;
        basis = theme;
        editing = saved;
        name.Text = saved?.Name ?? UniqueName(theme.Name + " (копия)");
        string[] fields = [theme.Background, theme.Normal, theme.Function, theme.Ink, theme.Selection];
        double[] values = [theme.Opacity, theme.Radius, theme.Shadow, theme.Glow];
        for (int i = 0; i < fields.Length; i++) colors[i].Text = fields[i];
        for (int i = 0; i < values.Length; i++) sliders[i].Value = values[i];
        filling = false;
        DrawPreview();
    }

    KeyboardTheme Draft()
    {
        string normal = colors[1].Text, function = colors[2].Text;
        var accents = basis.Accents;
        if (accents != null && (basis.Normal != normal || basis.Function != function))
            accents = Enumerable.Range(0, 6).Select(i => i == 0 ? normal : basis.Function != function ? function : accents[i]).ToArray();
        return basis with
        {
            Name = name.Text.Trim(), Background = colors[0].Text, Normal = normal, Function = function,
            Ink = colors[3].Text, Selection = colors[4].Text, Accents = accents,
            Opacity = sliders[0].Value, Radius = sliders[1].Value, Shadow = sliders[2].Value, Glow = sliders[3].Value
        };
    }

    void DrawPreview()
    {
        if (filling || sliders.Count != 4) return;
        var theme = Draft();
        try { KeyboardTheme.Validate(theme, checkName: false); }
        catch (InvalidDataException e) { message.Text = e.Message; return; }
        message.Text = editing == null ? "Изменения можно сохранить как пользовательскую тему." :
            "Чтобы переименовать тему, измените имя и сохраните.";
        if (ReferenceEquals(basis, KeyboardTheme.BuiltIns[1]) &&
            theme with { Name = basis.Name } == basis) theme = basis;
        preview.Background = KeyboardTheme.Brush(theme.Background);
        preview.CornerRadius = new CornerRadius(theme.Radius + 8);
        preview.Opacity = theme.Opacity;
        for (int i = 0; i < samples.Length; i++)
        {
            samples[i].ApplyTheme(theme);
            samples[i].Update(false, false, false, false, i == 2);
        }
    }

    string UniqueName(string original)
    {
        var stem = original.Length > 52 ? original[..52].TrimEnd() : original;
        string candidate = stem;
        for (int i = 2; configuration.All.Any(t => ThemeConfig.Same(t.Name, candidate)); i++)
            candidate = $"{stem} ({i})";
        return candidate;
    }

    void Commit(ThemeConfig next)
    {
        ThemeStore.Save(next);
        configuration = next;
        keyboard.ApplyTheme(next.Current);
        Rebind(next.Current);
        message.Text = $"Активна тема «{next.Current.Name}».";
    }

    void ApplySelected() => Guard(() =>
    {
        if (selector.SelectedItem is KeyboardTheme selected) Commit(configuration with { Active = selected.Name });
    });

    void SaveDraft() => Guard(() =>
    {
        var draft = Draft();
        KeyboardTheme.Validate(draft);
        var list = configuration.Custom.Where(t => t != editing).Append(draft).ToList();
        Commit(configuration with { Active = draft.Name, Custom = list });
    });

    void Delete() => Guard(() =>
    {
        if (editing is not { } target) { message.Text = "Удалить можно только сохранённую пользовательскую тему."; return; }
        if (MessageBox.Show(this, $"Удалить тему «{target.Name}»?", Title, MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
        Commit(configuration with
        {
            Custom = configuration.Custom.Where(t => t != target).ToList(),
            Active = ThemeConfig.Same(target.Name, configuration.Active) ? "Candy" : configuration.Active
        });
    });

    void Import() => Guard(() =>
    {
        var dialog = new OpenFileDialog { Filter = "Темы JSON (*.json)|*.json" };
        if (dialog.ShowDialog(this) != true) return;
        var imported = ThemeStore.Import(dialog.FileName);
        imported = imported with { Name = UniqueName(imported.Name) };
        Commit(configuration with { Active = imported.Name, Custom = [.. configuration.Custom, imported] });
    });

    void Export() => Guard(() =>
    {
        var draft = Draft();
        KeyboardTheme.Validate(draft);
        var dialog = new SaveFileDialog { Filter = "Темы JSON (*.json)|*.json", DefaultExt = ".json", AddExtension = true };
        if (dialog.ShowDialog(this) == true) ThemeStore.Export(dialog.FileName, draft);
    });

    void Guard(Action action)
    {
        try { action(); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Text.Json.JsonException or InvalidDataException)
        { message.Text = e.Message; }
    }
}
