using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;

namespace _18._11._26_client_CrossPlatform;

/// <summary>Создание нового спринта: название, цель и дата завершения.</summary>
public sealed class SprintWindow : Window
{
    private readonly TaskBoard _board;
    private readonly TextBox _name;
    private readonly TextBox _goal;
    private readonly DatePicker _end;
    private readonly TextBlock _error;

    public SprintWindow(TaskBoard board)
    {
        _board = board;

        Title = "Новый спринт";
        Width = 500;
        Height = 450;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = UiTheme.S(UiTheme.Surface);
        RequestedThemeVariant = UiTheme.Variant;
        FontFamily = UiTheme.Font;

        _name = Field(board.Sprint?.Name ?? "Спринт 2: Полировка");
        _goal = Field(board.Sprint?.Goal ?? "");
        _goal.AcceptsReturn = true;
        _goal.TextWrapping = TextWrapping.Wrap;
        _goal.Height = 86;
        _goal.VerticalContentAlignment = VerticalAlignment.Top;

        _end = new DatePicker
        {
            SelectedDate = new DateTimeOffset((board.Sprint?.End ?? DateTime.Today.AddDays(14)).Date),
            Height = 42,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Background = UiTheme.S(UiTheme.Rail),
            BorderBrush = UiTheme.S(UiTheme.Stroke),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8)
        };

        _error = new TextBlock
        {
            FontSize = 11.5,
            Foreground = UiTheme.S(UiTheme.Error),
            MinHeight = 18,
            Margin = new Thickness(0, 10, 0, 0)
        };

        Content = BuildContent();
        Opened += (_, _) => _name.Focus();
    }

    private Control BuildContent()
    {
        var root = new Grid { RowDefinitions = new RowDefinitions("*,Auto") };

        var stack = new StackPanel { Margin = new Thickness(26, 22, 26, 18) };
        stack.Children.Add(new TextBlock
        {
            Text = "Новый спринт",
            FontSize = 21,
            FontWeight = FontWeight.Bold,
            Foreground = UiTheme.S(UiTheme.Text)
        });
        stack.Children.Add(new TextBlock
        {
            Text = "Прогресс считается по всем задачам доски: готово / всего.",
            FontSize = 11.5,
            Foreground = UiTheme.S(UiTheme.Muted),
            Margin = new Thickness(0, 5, 0, 18)
        });

        stack.Children.Add(Label("НАЗВАНИЕ"));
        stack.Children.Add(_name);
        stack.Children.Add(Label("ЦЕЛЬ СПРИНТА", 14));
        stack.Children.Add(_goal);
        stack.Children.Add(Label("ДАТА ЗАВЕРШЕНИЯ", 14));
        stack.Children.Add(_end);
        stack.Children.Add(_error);

        var scroll = new ScrollViewer
        {
            Content = stack,
            VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto
        };
        root.Children.Add(scroll);

        var footer = new Border
        {
            Background = UiTheme.S(UiTheme.Panel),
            BorderBrush = UiTheme.S(UiTheme.Stroke),
            BorderThickness = new Thickness(0, 1, 0, 0),
            Padding = new Thickness(26, 14)
        };
        var buttons = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto") };
        buttons.Children.Add(new TextBlock
        {
            Text = "Задачи останутся на доске",
            FontSize = 10.5,
            Foreground = UiTheme.S(UiTheme.Faint),
            VerticalAlignment = VerticalAlignment.Center
        });

        var cancel = SecondaryButton("Отмена");
        cancel.Click += (_, _) => Close(false);
        Grid.SetColumn(cancel, 1);
        buttons.Children.Add(cancel);

        var create = PrimaryButton("Создать спринт");
        create.Margin = new Thickness(10, 0, 0, 0);
        create.Click += (_, _) => Save();
        Grid.SetColumn(create, 2);
        buttons.Children.Add(create);

        footer.Child = buttons;
        Grid.SetRow(footer, 1);
        root.Children.Add(footer);
        return root;
    }

    private void Save()
    {
        string name = (_name.Text ?? "").Trim();
        if (name.Length == 0)
        {
            _error.Text = "Введите название спринта.";
            _name.Focus();
            return;
        }

        DateTime end = _end.SelectedDate?.Date ?? DateTime.Today.AddDays(14);
        if (end <= DateTime.Today)
        {
            _error.Text = "Дата завершения должна быть в будущем.";
            return;
        }

        _board.CreateSprint(name, (_goal.Text ?? "").Trim(), end);
        Close(true);
    }

    private static TextBlock Label(string text, double top = 0) => new()
    {
        Text = text,
        FontSize = 9.5,
        FontWeight = FontWeight.SemiBold,
        Foreground = UiTheme.S(UiTheme.Muted),
        Margin = new Thickness(0, top, 0, 7)
    };

    private static TextBox Field(string text) => new()
    {
        Text = text,
        Height = 42,
        FontFamily = UiTheme.Font,
        FontSize = 13,
        Background = UiTheme.S(UiTheme.Rail),
        BorderBrush = UiTheme.S(UiTheme.Stroke),
        BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(8),
        Padding = new Thickness(12, 9),
        Foreground = UiTheme.S(UiTheme.Text),
        CaretBrush = UiTheme.S(UiTheme.Violet),
        SelectionBrush = UiTheme.S(UiTheme.Violet, 110)
    };

    private static Button PrimaryButton(string text) => new()
    {
        Content = text,
        Height = 40,
        Padding = new Thickness(20, 0),
        FontFamily = UiTheme.Font,
        FontSize = 12.5,
        FontWeight = FontWeight.SemiBold,
        Foreground = UiTheme.S(Colors.White),
        Background = UiTheme.S(UiTheme.Violet),
        BorderThickness = new Thickness(0),
        CornerRadius = new CornerRadius(8),
        HorizontalContentAlignment = HorizontalAlignment.Center,
        VerticalContentAlignment = VerticalAlignment.Center,
        Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand)
    };

    private static Button SecondaryButton(string text) => new()
    {
        Content = text,
        Height = 40,
        Padding = new Thickness(18, 0),
        FontFamily = UiTheme.Font,
        FontSize = 12.5,
        Foreground = UiTheme.S(UiTheme.Text),
        Background = UiTheme.S(UiTheme.Panel),
        BorderBrush = UiTheme.S(UiTheme.Stroke),
        BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(8),
        HorizontalContentAlignment = HorizontalAlignment.Center,
        VerticalContentAlignment = VerticalAlignment.Center,
        Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand)
    };
}
