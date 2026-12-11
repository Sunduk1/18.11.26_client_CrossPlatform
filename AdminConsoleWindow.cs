using System.Collections.Specialized;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace _18._11._26_client_CrossPlatform;

/// <summary>
/// Скрытая админ-панель. Открывается только по Ctrl+Shift+A и не содержит
/// полей ввода команд или журналов: вся служебная информация уходит в консоль.
/// </summary>
public sealed class AdminConsoleWindow : Window
{
    private readonly MainViewModel _vm;
    private readonly StackPanel _stats = new();
    private readonly ItemsControl _users;
    private readonly TextBlock _summary;

    public AdminConsoleWindow(MainViewModel vm)
    {
        _vm = vm;

        Title = "Админ-панель · Pulse Chat";
        Width = 820;
        Height = 600;
        MinWidth = 620;
        MinHeight = 420;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = UiTheme.WindowBackground();
        RequestedThemeVariant = UiTheme.Variant;

        var root = new Grid { RowDefinitions = new RowDefinitions("Auto,Auto,*,Auto") };

        var head = new Border
        {
            Padding = new Thickness(24, 18),
            Background = UiTheme.S(UiTheme.Rail),
            BorderBrush = UiTheme.S(UiTheme.Stroke),
            BorderThickness = new Thickness(0, 0, 0, 1),
            Child = new StackPanel
            {
                Children =
                {
                    new TextBlock
                    {
                        Text = "СКРЫТАЯ АДМИН-ПАНЕЛЬ",
                        FontFamily = UiTheme.Font,
                        FontSize = 10,
                        FontWeight = FontWeight.Bold,
                        Foreground = UiTheme.S(UiTheme.Cyan)
                    },
                    new TextBlock
                    {
                        Text = "Управление пространством",
                        FontFamily = UiTheme.Font,
                        FontSize = 21,
                        FontWeight = FontWeight.Bold,
                        Foreground = UiTheme.S(UiTheme.Text),
                        Margin = new Thickness(0, 2, 0, 0)
                    },
                    new TextBlock
                    {
                        Text = "Служебный вывод и отладочные события — только в консоли приложения. В интерфейсе нет команд и журналов.",
                        FontFamily = UiTheme.Font,
                        FontSize = 11,
                        Foreground = UiTheme.S(UiTheme.Muted),
                        Margin = new Thickness(0, 5, 0, 0),
                        TextWrapping = TextWrapping.Wrap
                    }
                }
            }
        };
        root.Children.Add(head);

        _stats.Margin = new Thickness(22, 16, 22, 8);
        Grid.SetRow(_stats, 1);
        root.Children.Add(_stats);

        _users = new ItemsControl
        {
            Margin = new Thickness(14, 0, 14, 0),
            ItemTemplate = new FuncDataTemplate<OnlineUser>((user, _) => BuildUserRow(user), false)
        };
        var scroll = new ScrollViewer
        {
            Content = _users,
            Margin = new Thickness(8, 0, 8, 0),
            Background = UiTheme.S(UiTheme.Rail),
            BorderBrush = UiTheme.S(UiTheme.Stroke),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto
        };
        Grid.SetRow(scroll, 2);
        root.Children.Add(scroll);

        var footer = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto"),
            Margin = new Thickness(22, 14, 22, 18)
        };
        _summary = new TextBlock
        {
            FontFamily = UiTheme.Font,
            FontSize = 10,
            Foreground = UiTheme.S(UiTheme.Faint),
            VerticalAlignment = VerticalAlignment.Center
        };
        footer.Children.Add(_summary);

        var refresh = SettingsKit.Ghost("Обновить данные", 36);
        refresh.Click += (_, _) =>
        {
            _vm.RequestUsers();
            AppLog.Info("admin", "Manual refresh requested from hidden admin panel");
            Refresh();
        };
        Grid.SetColumn(refresh, 1);
        footer.Children.Add(refresh);

        var copy = SettingsKit.Primary("Скопировать сводку", 36);
        copy.Margin = new Thickness(8, 0, 0, 0);
        copy.Click += async (_, _) =>
        {
            string text = $"Pulse Workspace · {_vm.Endpoint}\n" +
                          $"Администратор: {_vm.CurrentUser}\n" +
                          $"Участников онлайн: {_vm.OnlineUsers.Count}\n" +
                          $"Сообщений в канале: {_vm.Messages.Count}\n" +
                          $"Текущий канал: #{_vm.CurrentChannel}";
            var top = TopLevel.GetTopLevel(this);
            if (top?.Clipboard is not null) await top.Clipboard.SetTextAsync(text);
            AppLog.Info("admin", "Admin summary copied to clipboard");
            _summary.Text = "Сводка скопирована в буфер обмена";
        };
        Grid.SetColumn(copy, 2);
        footer.Children.Add(copy);

        Grid.SetRow(footer, 3);
        root.Children.Add(footer);

        Content = root;

        _vm.OnlineUsers.CollectionChanged += OnUsersChanged;
        Closed += (_, _) =>
        {
            _vm.OnlineUsers.CollectionChanged -= OnUsersChanged;
            AppLog.Info("admin", "Hidden admin panel closed");
        };
        Refresh();
    }

    private void OnUsersChanged(object? sender, NotifyCollectionChangedEventArgs e) =>
        Dispatcher.UIThread.Post(Refresh);

    private void Refresh()
    {
        _stats.Children.Clear();
        _stats.Children.Add(new WrapPanel());
        var wrap = (WrapPanel)_stats.Children[0];
        wrap.Children.Add(StatCard("Участники", _vm.OnlineUsers.Count.ToString(), UiTheme.Violet));
        wrap.Children.Add(StatCard("Сообщения", _vm.Messages.Count.ToString(), UiTheme.Cyan));
        wrap.Children.Add(StatCard("Роль", _vm.IsAdmin ? "Admin" : "User", UiTheme.Yellow));
        wrap.Children.Add(StatCard("Сервер", _vm.Endpoint, UiTheme.Orange));

        _users.ItemsSource = _vm.OnlineUsers;
        _summary.Text = $"Администратор: {_vm.CurrentUser} · канал #{_vm.CurrentChannel}";
    }

    private static Border StatCard(string label, string value, Color color)
    {
        var stack = new StackPanel();
        stack.Children.Add(new TextBlock
        {
            Text = label.ToUpperInvariant(),
            FontFamily = UiTheme.Font,
            FontSize = 9,
            FontWeight = FontWeight.SemiBold,
            Foreground = UiTheme.S(UiTheme.Faint)
        });
        stack.Children.Add(new TextBlock
        {
            Text = value,
            FontFamily = UiTheme.Font,
            FontSize = 18,
            FontWeight = FontWeight.Bold,
            Foreground = UiTheme.S(color),
            Margin = new Thickness(0, 3, 0, 0)
        });

        return new Border
        {
            Width = 176,
            Margin = new Thickness(0, 0, 10, 10),
            Padding = new Thickness(14, 12),
            Background = UiTheme.S(UiTheme.Panel),
            BorderBrush = UiTheme.S(UiTheme.Stroke),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Child = stack
        };
    }

    private static Control BuildUserRow(OnlineUser user)
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), Margin = new Thickness(10, 5) };
        grid.Children.Add(UiTheme.Avatar(user.Name, 30));
        var text = new StackPanel { Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        text.Children.Add(new TextBlock
        {
            Text = user.Name + (user.IsSelf ? " · вы" : ""),
            FontFamily = UiTheme.Font,
            FontSize = 12,
            FontWeight = FontWeight.SemiBold,
            Foreground = UiTheme.S(UiTheme.Text)
        });
        text.Children.Add(new TextBlock
        {
            Text = user.IsAdmin ? "Администратор" : "Участник",
            FontFamily = UiTheme.Font,
            FontSize = 9.5,
            Foreground = UiTheme.S(UiTheme.Muted)
        });
        Grid.SetColumn(text, 1);
        grid.Children.Add(text);
        var status = new TextBlock
        {
            Text = user.IsAdmin ? "ADMIN" : "USER",
            FontFamily = UiTheme.Font,
            FontSize = 9,
            FontWeight = FontWeight.Bold,
            Foreground = UiTheme.S(user.IsAdmin ? UiTheme.Violet : UiTheme.Cyan),
            VerticalAlignment = VerticalAlignment.Center
        };
        Grid.SetColumn(status, 2);
        grid.Children.Add(status);
        return new Border
        {
            Background = UiTheme.S(UiTheme.Panel),
            BorderBrush = UiTheme.S(UiTheme.Stroke),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Margin = new Thickness(6, 3),
            Padding = new Thickness(2, 0),
            Child = grid
        };
    }
}
