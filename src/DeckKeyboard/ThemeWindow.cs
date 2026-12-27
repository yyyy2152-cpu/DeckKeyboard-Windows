using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Microsoft.Win32;

namespace DeckKeyboard;

internal sealed class ThemeWindow : UserControl
{
    readonly MainWindow keyboard;
    readonly ComboBox selector = new() { MinWidth = 210 };
    readonly WrapPanel gallery = new();
    readonly ComboBox category = new() { ItemsSource = new[] { UiLanguage.Text("Стандартные", "Standard"), UiLanguage.Text("Игровые", "Game themes"), UiLanguage.Text("Пользовательские", "Custom") } };
    bool galleryReady;
    static readonly Dictionary<KeyboardTheme, System.Windows.Media.Imaging.BitmapSource> galleryImages = new();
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

    internal ThemeWindow(MainWindow keyboard, bool games = false, bool capture = false)
    {
        this.keyboard = keyboard;
        if (capture) configuration = new ThemeConfig();
        var display = new FrameworkElementFactory(typeof(TextBlock));
        display.SetBinding(TextBlock.TextProperty, new System.Windows.Data.Binding("Name"));
        selector.ItemTemplate = new DataTemplate { VisualTree = display };
        var body = new StackPanel { Margin = new Thickness(0) };
        Content = body;
        body.Children.Add(new TextBlock { Text = UiLanguage.Text("Тема клавиатуры", "Keyboard theme"), FontSize = 20, FontWeight = FontWeights.SemiBold });
        var choose = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
        choose.Children.Add(selector);
        AddButton(choose, UiLanguage.Text("Применить", "Apply"), ApplySelected);
        body.Children.Add(choose);
        var gallerySection = new Expander { Header = new TextBlock { Text = UiLanguage.Text("Галерея тем", "Theme gallery"), Foreground = ShellPalette.Ink }, Content = gallery, IsExpanded = true,
            Margin = new Thickness(0, 8, 0, 0) };
        body.Children.Add(gallerySection);
        body.Children.Insert(body.Children.Count - 1, category);
        category.SelectedIndex = games ? 1 : 0;
        category.SelectionChanged += (_, _) => { if (galleryReady) RenderGallery(); };
        Loaded += (_, _) => { galleryReady = true; RenderGallery(); };
        var row = new UniformGrid { Rows = 1 };
        foreach (var cap in samples) row.Children.Add(cap);
        preview.Child = row;
        preview.Height = 75;
        body.Children.Add(preview);
        AddField(body, UiLanguage.Text("Имя пользовательской темы", "Custom theme name"), name);
        foreach (var title in new[] { UiLanguage.Text("Фон", "Background"), UiLanguage.Text("Обычные клавиши", "Regular keys"), UiLanguage.Text("Функциональные клавиши", "Function keys"), UiLanguage.Text("Символы", "Key labels"), UiLanguage.Text("Выбранная клавиша", "Selected key") })
        {
            var field = new TextBox { MaxLength = 7 };
            var group = new DockPanel();
            var pick = new Button { Content = UiLanguage.Text("Цвет…", "Color…"), Margin = new Thickness(6, 0, 0, 0) };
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
        AddSlider(body, UiLanguage.Text("Непрозрачность", "Opacity"), .35, 1, .01);
        AddSlider(body, UiLanguage.Text("Скругление", "Corner radius"), 0, 24, 1);
        AddSlider(body, UiLanguage.Text("Тень", "Shadow"), 0, 1, .05);
        AddSlider(body, UiLanguage.Text("Свечение", "Glow"), 0, 1, .05);
        var actions = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
        AddButton(actions, UiLanguage.Text("Сохранить и применить", "Save and apply"), SaveDraft);
        AddButton(actions, UiLanguage.Text("Создать копию", "Duplicate"), () => { editing = null; name.Text = UniqueName(UiLanguage.Text("Моя тема", "My theme")); name.Focus(); });
        AddButton(actions, UiLanguage.Text("Удалить", "Delete"), Delete);
        AddButton(actions, UiLanguage.Text("Импорт JSON", "Import JSON"), Import);
        AddButton(actions, UiLanguage.Text("Экспорт JSON", "Export JSON"), Export);
        body.Children.Add(actions);
        body.Children.Add(message);
        selector.SelectionChanged += (_, _) =>
        {
            if (selector.SelectedItem is KeyboardTheme selected)
                LoadDraft(selected, configuration.Custom.Contains(selected) ? selected : null);
        };
        Rebind(configuration.Current);
    }

    void RenderGallery()
    {
        gallery.Children.Clear();
        var entries = category.SelectedIndex switch
        {
            1 => KeyboardTheme.BuiltIns.Where(t => t.Look != GameLook.None),
            2 => configuration.Custom.AsEnumerable(),
            _ => KeyboardTheme.BuiltIns.Where(t => t.Look == GameLook.None)
        };
        if (!entries.Any()) gallery.Children.Add(new TextBlock { Text = UiLanguage.Text("Сохраните свою тему или импортируйте JSON.", "Save a custom theme or import JSON.") });
        foreach (var theme in entries)
        {
            if (!galleryImages.TryGetValue(theme, out var bitmap))
            {
                bitmap = ThemeThumbnail.Render(theme);
                if (KeyboardTheme.BuiltIns.Contains(theme)) galleryImages[theme] = bitmap;
            }
            var card = new StackPanel();
            var thumbnail = new Image { Source = bitmap, Width = 218, Height = 53, Stretch = System.Windows.Media.Stretch.Uniform };
            card.Children.Add(thumbnail);
            card.Children.Add(new TextBlock { Text = ThemeConfig.Same(theme.Name, configuration.Active) ? "✓  " + theme.Name : theme.Name, FontWeight = FontWeights.SemiBold, Margin = new Thickness(2, 4, 2, 0) });
            var button = new Button { Content = card, Margin = new Thickness(3), Padding = new Thickness(5),
                ToolTip = UiLanguage.Text("Выбрать тему для предпросмотра", "Preview and apply theme") };
            if (ThemeConfig.Same(theme.Name, configuration.Active)) button.BorderBrush = ShellPalette.Accent;
            button.Click += (_, _) => { selector.SelectedItem = theme; ApplySelected(); };
            gallery.Children.Add(button);
        }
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
        name.Text = saved?.Name ?? UniqueName(theme.Name + UiLanguage.Text(" (копия)", " (copy)"));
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
        message.Text = editing == null ? UiLanguage.Text("Изменения можно сохранить как пользовательскую тему.", "Save changes as a custom theme.") :
            UiLanguage.Text("Чтобы переименовать тему, измените имя и сохраните.", "Edit the name and save to rename this theme.");
        if (ReferenceEquals(basis, KeyboardTheme.BuiltIns[1]) &&
            theme with { Name = basis.Name } == basis) theme = basis;
        preview.Background = GameArt.Panel(theme);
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
        if (galleryReady) Dispatcher.BeginInvoke(() => RenderGallery());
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
        if (editing is not { } target) { message.Text = UiLanguage.Text("Удалить можно только сохранённую пользовательскую тему.", "Only saved custom themes can be deleted."); return; }
        if (MessageBox.Show($"Удалить тему «{target.Name}»?", "Deck Keyboard", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
        Commit(configuration with
        {
            Custom = configuration.Custom.Where(t => t != target).ToList(),
            Active = ThemeConfig.Same(target.Name, configuration.Active) ? "Candy" : configuration.Active
        });
    });

    void Import() => Guard(() =>
    {
        var dialog = new OpenFileDialog { Filter = UiLanguage.Text("Темы JSON (*.json)|*.json", "JSON themes (*.json)|*.json") };
        if (dialog.ShowDialog() != true) return;
        var imported = ThemeStore.Import(dialog.FileName);
        imported = imported with { Name = UniqueName(imported.Name) };
        Commit(configuration with { Active = imported.Name, Custom = [.. configuration.Custom, imported] });
    });

    void Export() => Guard(() =>
    {
        var draft = Draft();
        KeyboardTheme.Validate(draft);
        var dialog = new SaveFileDialog { Filter = UiLanguage.Text("Темы JSON (*.json)|*.json", "JSON themes (*.json)|*.json"), DefaultExt = ".json", AddExtension = true };
        if (dialog.ShowDialog() == true) ThemeStore.Export(dialog.FileName, draft);
    });

    void Guard(Action action)
    {
        try { action(); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Text.Json.JsonException or InvalidDataException)
        { message.Text = e.Message; }
    }
}
