using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace _18._11._26_client_CrossPlatform;

/// <summary>
/// Справочник команд чата. Полей ввода и журналов нет: команды можно только
/// просмотреть и скопировать, а служебный вывод идёт в консоль приложения.
/// </summary>
public sealed class CommandHelpWindow : Window
{
    private readonly MainViewModel _vm;
    private readonly TextBlock _hint;
    private readonly StackPanel _content = new();

    public CommandHelpWindow(MainViewModel vm)
    {
        _vm = vm;
        Title = "Справка · Pulse Chat";
        Width = 760;
        Height = 560;
        MinWidth = 520;
        MinHeight = 380;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = UiTheme.WindowBackground();

        var root = new Grid { RowDefinitions = new RowDefinitions("Auto,*,Auto") };

        var head = new Border
        {
            Padding = new Thickness(22, 18),
            Background = UiTheme.S(UiTheme.Rail),
            BorderBrush = UiTheme.S(UiTheme.Stroke),
            BorderThickness = new Thickness(0, 0, 0, 1),
            Child = new StackPanel
            {
                Children =
                {
                    new TextBlock
                    {
                        Text = "СПРАВКА",
                        FontFamily = UiTheme.Font,
                        FontSize = 10,
                        FontWeight = FontWeight.Bold,
                        Foreground = UiTheme.S(UiTheme.Violet)
                    },
                    new TextBlock
                    {
                        Text = "Команды чата",
                        FontFamily = UiTheme.Font,
                        FontSize = 20,
                        FontWeight = FontWeight.Bold,
                        Foreground = UiTheme.S(UiTheme.Text),
                        Margin = new Thickness(0, 2, 0, 0)
                    },
                    new TextBlock
                    {
                        Text = "Нажмите на команду, чтобы скопировать её. Служебные ответы выводятся только в консоль.",
                        FontFamily = UiTheme.Font,
                        FontSize = 11,
                        Foreground = UiTheme.S(UiTheme.Muted),
                        Margin = new Thickness(0, 4, 0, 0)
                    }
                }
            }
        };
        root.Children.Add(head);

        _content.Margin = new Thickness(18, 14, 18, 8);
        var list = new ScrollViewer
        {
            Background = UiTheme.S(UiTheme.Rail),
            BorderBrush = UiTheme.S(UiTheme.Stroke),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Margin = new Thickness(18, 14, 18, 8),
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Content = _content
        };
        Grid.SetRow(list, 1);
        root.Children.Add(list);

        _hint = new TextBlock
        {
            FontFamily = UiTheme.Font,
            FontSize = 10.5,
            Foreground = UiTheme.S(UiTheme.Cyan),
            Margin = new Thickness(20, 4, 20, 16),
            MinHeight = 16
        };
        Grid.SetRow(_hint, 2);
        root.Children.Add(_hint);

        Content = root;
        BuildGroups();
    }

    /// <summary>Совместимость с MainWindow.RefreshUi: в справке нет админ-раздела.</summary>
    public void RefreshAccess()
    {
        // Административные команды больше не отображаются в интерфейсе.
    }

    private void BuildGroups()
    {
        _content.Children.Clear();
        _content.Children.Add(BuildGroup("ОБЩИЕ КОМАНДЫ", CommandCatalog.Common));
    }

    private StackPanel BuildGroup(string title, IReadOnlyList<CommandInfo> commands)
    {
        var group = new StackPanel { Margin = new Thickness(0, 0, 0, 10) };
        group.Children.Add(new TextBlock
        {
            Text = title,
            FontFamily = UiTheme.Font,
            FontSize = 9.5,
            FontWeight = FontWeight.SemiBold,
            Foreground = UiTheme.S(UiTheme.Muted),
            Margin = new Thickness(2, 4, 0, 8)
        });

        foreach (var info in commands)
        {
            var name = new TextBlock
            {
                Text = info.Syntax,
                FontFamily = UiTheme.MonoFont,
                FontSize = 12,
                Foreground = UiTheme.S(UiTheme.Cyan),
                TextWrapping = TextWrapping.Wrap
            };
            var description = new TextBlock
            {
                Text = info.Description,
                FontFamily = UiTheme.Font,
                FontSize = 11,
                Foreground = UiTheme.S(UiTheme.Muted),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(12, 2, 0, 0)
            };
            var row = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
            row.Children.Add(name);
            Grid.SetColumn(description, 1);
            row.Children.Add(description);

            var button = new Button
            {
                Content = row,
                Background = UiTheme.S(UiTheme.Panel),
                BorderBrush = UiTheme.S(UiTheme.Stroke),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12, 9),
                Margin = new Thickness(0, 0, 0, 6),
                HorizontalContentAlignment = HorizontalAlignment.Left,
                VerticalContentAlignment = VerticalAlignment.Center,
                Cursor = new Cursor(StandardCursorType.Hand)
            };
            button.Click += async (_, _) =>
            {
                var top = TopLevel.GetTopLevel(this);
                if (top?.Clipboard is not null)
                {
                    await top.Clipboard.SetTextAsync(info.Syntax);
                    _hint.Text = $"Скопировано: {info.Syntax}";
                    AppLog.Info("help", $"Command copied: {info.Syntax}");
                }
            };
            button.PointerEntered += (_, _) => button.Background = UiTheme.S(UiTheme.SurfaceLight);
            button.PointerExited += (_, _) => button.Background = UiTheme.S(UiTheme.Panel);
            group.Children.Add(button);
        }

        return group;
    }
}
