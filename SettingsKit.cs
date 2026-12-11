using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace _18._11._26_client_CrossPlatform;

/// <summary>Небольшой набор визуальных примитивов для окон настроек.</summary>
internal static class SettingsKit
{
    public static TextBlock Eyebrow(string text) => new()
    {
        Text = text.ToUpperInvariant(),
        FontFamily = UiTheme.Font,
        FontSize = 9.5,
        FontWeight = FontWeight.SemiBold,
        Foreground = UiTheme.S(UiTheme.Faint),
        Margin = new Thickness(0, 0, 0, 6)
    };

    public static TextBlock Title(string text, double size = 21) => new()
    {
        Text = text,
        FontFamily = UiTheme.Font,
        FontSize = size,
        FontWeight = FontWeight.Bold,
        Foreground = UiTheme.S(UiTheme.Text)
    };

    public static TextBlock Caption(string text) => new()
    {
        Text = text,
        FontFamily = UiTheme.Font,
        FontSize = 11.5,
        LineHeight = 18,
        Foreground = UiTheme.S(UiTheme.Muted),
        TextWrapping = TextWrapping.Wrap,
        Margin = new Thickness(0, 4, 0, 0)
    };

    public static TextBlock Hint(string text) => new()
    {
        Text = text,
        FontFamily = UiTheme.Font,
        FontSize = 10,
        LineHeight = 15,
        Foreground = UiTheme.S(UiTheme.Faint),
        TextWrapping = TextWrapping.Wrap
    };

    public static TextBox Field(string watermark, string value = "") => new()
    {
        Watermark = watermark,
        Text = value,
        Height = 40,
        FontFamily = UiTheme.Font,
        FontSize = 12.5,
        Background = UiTheme.S(UiTheme.Surface),
        BorderBrush = UiTheme.S(UiTheme.Stroke),
        BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(8),
        Padding = new Thickness(12, 0),
        Foreground = UiTheme.S(UiTheme.Text),
        CaretBrush = UiTheme.S(UiTheme.Violet),
        SelectionBrush = UiTheme.S(90, UiTheme.Violet.R, UiTheme.Violet.G, UiTheme.Violet.B)
    };

    public static Border Card(Control child, Color? background = null) => new()
    {
        Background = UiTheme.S(background ?? UiTheme.Panel),
        BorderBrush = UiTheme.S(UiTheme.Stroke),
        BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(10),
        Padding = new Thickness(16, 14),
        Child = child
    };

    public static Control Divider() => new Border
    {
        Height = 1,
        Background = UiTheme.S(UiTheme.Stroke),
        Margin = new Thickness(0, 14, 0, 14)
    };

    public static Button Primary(string text, double height = 38) => new()
    {
        Content = text,
        Height = height,
        MinWidth = 120,
        Padding = new Thickness(18, 0),
        FontFamily = UiTheme.Font,
        FontSize = 12,
        FontWeight = FontWeight.SemiBold,
        Foreground = UiTheme.S(Colors.White),
        Background = UiTheme.Accent(),
        BorderThickness = new Thickness(0),
        CornerRadius = new CornerRadius(8),
        HorizontalContentAlignment = HorizontalAlignment.Center,
        VerticalContentAlignment = VerticalAlignment.Center,
        Cursor = new Cursor(StandardCursorType.Hand)
    };

    public static Button Ghost(string text, double height = 38) => new()
    {
        Content = text,
        Height = height,
        MinWidth = 96,
        Padding = new Thickness(16, 0),
        FontFamily = UiTheme.Font,
        FontSize = 12,
        FontWeight = FontWeight.SemiBold,
        Foreground = UiTheme.S(UiTheme.Text),
        Background = UiTheme.S(UiTheme.Stroke),
        BorderThickness = new Thickness(0),
        CornerRadius = new CornerRadius(8),
        HorizontalContentAlignment = HorizontalAlignment.Center,
        VerticalContentAlignment = VerticalAlignment.Center,
        Cursor = new Cursor(StandardCursorType.Hand)
    };

    public static Button Danger(string text, double height = 38) => new()
    {
        Content = text,
        Height = height,
        MinWidth = 120,
        Padding = new Thickness(18, 0),
        FontFamily = UiTheme.Font,
        FontSize = 12,
        FontWeight = FontWeight.SemiBold,
        Foreground = UiTheme.S(Colors.White),
        Background = UiTheme.S(UiTheme.Error),
        BorderThickness = new Thickness(0),
        CornerRadius = new CornerRadius(8),
        HorizontalContentAlignment = HorizontalAlignment.Center,
        VerticalContentAlignment = VerticalAlignment.Center,
        Cursor = new Cursor(StandardCursorType.Hand)
    };

    /// <summary>Строка настройки с заголовком, подписью и переключателем.</summary>
    public static Control Toggle(string title, string description, bool initial, Action<bool>? changed = null)
    {
        var toggle = new ToggleSwitch
        {
            IsChecked = initial,
            OnContent = "",
            OffContent = "",
            VerticalAlignment = VerticalAlignment.Center
        };
        toggle.IsCheckedChanged += (_, _) => changed?.Invoke(toggle.IsChecked == true);

        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        var text = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 16, 0) };
        text.Children.Add(new TextBlock
        {
            Text = title,
            FontFamily = UiTheme.Font,
            FontSize = 12.5,
            FontWeight = FontWeight.SemiBold,
            Foreground = UiTheme.S(UiTheme.Text)
        });
        text.Children.Add(new TextBlock
        {
            Text = description,
            FontFamily = UiTheme.Font,
            FontSize = 10.5,
            LineHeight = 15,
            Foreground = UiTheme.S(UiTheme.Muted),
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 3, 0, 0)
        });
        grid.Children.Add(text);
        Grid.SetColumn(toggle, 1);
        grid.Children.Add(toggle);
        return Card(grid);
    }

    public static Button Nav(string text, Action click)
    {
        var button = new Button
        {
            Content = text,
            Height = 34,
            Padding = new Thickness(12, 0),
            HorizontalContentAlignment = HorizontalAlignment.Left,
            VerticalContentAlignment = VerticalAlignment.Center,
            FontFamily = UiTheme.Font,
            FontSize = 12,
            Foreground = UiTheme.S(UiTheme.Muted),
            Background = UiTheme.S(0, 0, 0, 0),
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(6),
            Cursor = new Cursor(StandardCursorType.Hand)
        };
        button.Click += (_, _) => click();
        return button;
    }
}
