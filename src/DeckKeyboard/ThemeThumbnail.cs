using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace DeckKeyboard;

internal static class ThemeThumbnail
{
    internal static BitmapSource Render(KeyboardTheme theme)
    {
        const int width = 750, height = 172;
        var panel = new Border { Background = GameArt.Panel(theme), CornerRadius = new CornerRadius(10), Padding = new Thickness(5) };
        var body = new Grid();
        panel.Child = body;
        foreach (var specs in Layout.Rows)
        {
            var line = new Grid();
            Grid.SetRow(line, body.RowDefinitions.Count);
            body.RowDefinitions.Add(new RowDefinition());
            body.Children.Add(line);
            foreach (var spec in specs)
            {
                var key = new Keycap(spec, 0) { Margin = new Thickness(2) };
                key.ApplyTheme(theme);
                key.Update(false, false, false, false, spec.Id == "ENTER");
                Grid.SetColumn(key, line.ColumnDefinitions.Count);
                line.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(spec.Weight, GridUnitType.Star) });
                line.Children.Add(key);
            }
        }
        panel.Measure(new Size(width, height));
        panel.Arrange(new Rect(0, 0, width, height));
        panel.UpdateLayout();
        var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(panel);
        bitmap.Freeze();
        return bitmap;
    }
}
