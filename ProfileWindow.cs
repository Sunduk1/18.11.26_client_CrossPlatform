using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Media;

namespace _18._11._26_client_CrossPlatform;

/// <summary>
/// Карточка профиля в стиле Discord: баннер, аватар, статус, «о себе»
/// и кнопка редактирования для собственного профиля.
/// </summary>
public sealed class ProfileWindow : Window
{
    private UserProfile _profile;

    /// <summary>Запрос на редактирование профиля (подписывается владелец окна).</summary>
    public event EventHandler? EditRequested;

    public ProfileWindow(UserProfile profile)
    {
        _profile = profile ?? new UserProfile();

        Title = "Профиль · Pulse Chat";
        Width = 520;
        Height = 660;
        MinWidth = 440;
        MinHeight = 560;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        RequestedThemeVariant = UiTheme.Variant;
        Background = UiTheme.WindowBackground();

        Content = BuildRoot();
    }

    /// <summary>Пересобрать карточку после изменения профиля. Подписка на EditRequested сохраняется.</summary>
    public void UpdateProfile(UserProfile profile)
    {
        _profile = profile ?? new UserProfile();
        Content = BuildRoot();
    }

    // ------------------------------------------------------------------ Компоновка

    private Control BuildRoot()
    {
        return new ScrollViewer
        {
            Padding = new Thickness(18),
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Content = BuildCard()
        };
    }

    private Border BuildCard()
    {
        var card = new Border
        {
            CornerRadius = new CornerRadius(24),
            Background = UiTheme.Glass(),
            BorderBrush = UiTheme.S(UiTheme.Stroke),
            BorderThickness = new Thickness(1),
            BoxShadow = UiTheme.CardShadow(),
            ClipToBounds = true,
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top
        };

        var body = new StackPanel();
        body.Children.Add(BuildBanner());
        body.Children.Add(BuildDetails());
        body.Children.Add(BuildActions());

        card.Child = body;
        return card;
    }

    /// <summary>Баннер с плавным затемнением и аватаром, выступающим за его нижнюю границу.</summary>
    private Control BuildBanner()
    {
        var header = new Grid { Height = 178 };

        var banner = new Border
        {
            Height = 132,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top,
            Background = UiTheme.ProfileBanner(_profile)
        };

        // Мягкое затемнение снизу, чтобы баннер не спорил с карточкой.
        var overlay = new Border
        {
            Height = 132,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top,
            IsHitTestVisible = false,
            Background = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
                GradientStops = new GradientStops
                {
                    new GradientStop(Color.FromArgb(0, UiTheme.Panel.R, UiTheme.Panel.G, UiTheme.Panel.B), 0),
                    new GradientStop(Color.FromArgb(170, UiTheme.Panel.R, UiTheme.Panel.G, UiTheme.Panel.B), 1)
                }
            }
        };

        var avatar = UiTheme.Avatar(_profile, 92);
        avatar.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left;
        avatar.VerticalAlignment = Avalonia.Layout.VerticalAlignment.Bottom;
        avatar.Margin = new Thickness(24, 0, 0, 0);
        avatar.BorderBrush = UiTheme.S(UiTheme.Panel);
        avatar.BorderThickness = new Thickness(4);

        header.Children.Add(banner);
        header.Children.Add(overlay);
        header.Children.Add(avatar);
        return header;
    }

    private Control BuildDetails()
    {
        var stack = new StackPanel { Margin = new Thickness(24, 12, 24, 4) };

        // Имя и бейдж роли.
        var nameRow = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,Auto"),
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center
        };
        nameRow.Children.Add(new TextBlock
        {
            Text = NameText,
            FontFamily = UiTheme.Font,
            FontSize = 24,
            FontWeight = FontWeight.Bold,
            Foreground = UiTheme.S(UiTheme.Text),
            TextTrimming = TextTrimming.CharacterEllipsis,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center
        });
        var badge = BuildRoleBadge();
        Grid.SetColumn(badge, 1);
        nameRow.Children.Add(badge);
        stack.Children.Add(nameRow);

        stack.Children.Add(new TextBlock
        {
            Text = HandleText,
            FontFamily = UiTheme.Font,
            FontSize = 12.5,
            Foreground = UiTheme.S(UiTheme.Muted),
            Margin = new Thickness(0, 2, 0, 0),
            TextTrimming = TextTrimming.CharacterEllipsis
        });

        // Индикатор присутствия.
        var presence = new StackPanel
        {
            Orientation = Avalonia.Layout.Orientation.Horizontal,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
            Margin = new Thickness(0, 10, 0, 0)
        };
        presence.Children.Add(new Border
        {
            Width = 8,
            Height = 8,
            CornerRadius = new CornerRadius(4),
            Background = UiTheme.S(_profile.IsOnline ? UiTheme.Cyan : UiTheme.Muted),
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center
        });
        presence.Children.Add(new TextBlock
        {
            Text = _profile.IsOnline ? "В сети" : "Не в сети",
            FontFamily = UiTheme.Font,
            FontSize = 11.5,
            Foreground = UiTheme.S(_profile.IsOnline ? UiTheme.Text : UiTheme.Muted),
            Margin = new Thickness(7, 0, 0, 0)
        });
        stack.Children.Add(presence);

        stack.Children.Add(BuildStatusChip());

        // Раздел «О себе».
        stack.Children.Add(SectionLabel("О СЕБЕ"));
        stack.Children.Add(new TextBlock
        {
            Text = BioText,
            FontFamily = UiTheme.Font,
            FontSize = 12.5,
            Foreground = UiTheme.S(UiTheme.Text),
            TextWrapping = TextWrapping.Wrap,
            LineHeight = 20
        });

        stack.Children.Add(BuildInfoCard());
        return stack;
    }

    private Border BuildRoleBadge()
    {
        bool admin = _profile.IsAdmin;
        return new Border
        {
            CornerRadius = new CornerRadius(999),
            Background = admin ? UiTheme.S(UiTheme.Violet, 62) : UiTheme.S(UiTheme.SurfaceLight),
            BorderBrush = admin ? UiTheme.S(UiTheme.Violet, 150) : UiTheme.S(UiTheme.Stroke),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(8, 3),
            Margin = new Thickness(10, 4, 0, 0),
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
            Child = new TextBlock
            {
                Text = admin ? "ADMIN" : "USER",
                FontFamily = UiTheme.Font,
                FontSize = 9.5,
                FontWeight = FontWeight.Bold,
                Foreground = UiTheme.S(admin ? UiTheme.Violet : UiTheme.Muted)
            }
        };
    }

    private Border BuildStatusChip()
    {
        // Эмодзи и текст в одном блоке: чип корректно переносится на узком окне.
        var content = new TextBlock
        {
            Text = "💬 " + StatusText,
            FontFamily = UiTheme.Font,
            FontSize = 12,
            Foreground = UiTheme.S(UiTheme.Text),
            TextWrapping = TextWrapping.Wrap,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center
        };

        return new Border
        {
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left,
            CornerRadius = new CornerRadius(999),
            Background = UiTheme.S(UiTheme.SurfaceLight),
            BorderBrush = UiTheme.S(UiTheme.Stroke),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(12, 7),
            Margin = new Thickness(0, 10, 0, 0),
            Child = content
        };
    }

    private Border BuildInfoCard()
    {
        var rows = new StackPanel
        {
            Margin = new Thickness(14, 4),
            Children =
            {
                BuildInfoRow("Имя пользователя", HandleText),
                BuildSeparator(),
                BuildInfoRow("Роль", RoleText),
                BuildSeparator(),
                BuildInfoRow("Статус", StatusText)
            }
        };

        return new Border
        {
            CornerRadius = new CornerRadius(14),
            Background = UiTheme.S(UiTheme.Surface),
            BorderBrush = UiTheme.S(UiTheme.Stroke),
            BorderThickness = new Thickness(1),
            Margin = new Thickness(0, 18, 0, 0),
            Child = rows
        };
    }

    private static Grid BuildInfoRow(string label, string value)
    {
        var row = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("150,*"),
            Margin = new Thickness(0, 9)
        };
        row.Children.Add(new TextBlock
        {
            Text = label,
            FontFamily = UiTheme.Font,
            FontSize = 11,
            Foreground = UiTheme.S(UiTheme.Muted),
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center
        });
        var text = new TextBlock
        {
            Text = value,
            FontFamily = UiTheme.Font,
            FontSize = 12,
            Foreground = UiTheme.S(UiTheme.Text),
            TextWrapping = TextWrapping.Wrap,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center
        };
        Grid.SetColumn(text, 1);
        row.Children.Add(text);
        return row;
    }

    private static Border BuildSeparator() => new()
    {
        Height = 1,
        Background = UiTheme.S(UiTheme.Stroke)
    };

    private Control BuildActions()
    {
        var actions = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,Auto"),
            Margin = new Thickness(24, 14, 24, 24)
        };

        if (_profile.IsSelf)
        {
            var edit = BuildAccentButton("Редактировать профиль");
            edit.Margin = new Thickness(0, 0, 10, 0);
            edit.Click += (_, _) => EditRequested?.Invoke(this, EventArgs.Empty);
            actions.Children.Add(edit);
        }

        var close = new Button
        {
            Content = "Закрыть",
            Height = 42,
            MinWidth = 112,
            FontFamily = UiTheme.Font,
            FontSize = 12,
            FontWeight = FontWeight.SemiBold,
            Foreground = UiTheme.S(UiTheme.Text),
            Background = UiTheme.S(UiTheme.SurfaceLight),
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(11),
            Padding = new Thickness(18, 0),
            HorizontalContentAlignment = Avalonia.Layout.HorizontalAlignment.Center,
            VerticalContentAlignment = Avalonia.Layout.VerticalAlignment.Center,
            Cursor = new Cursor(StandardCursorType.Hand)
        };
        close.PointerEntered += (_, _) => close.Background = UiTheme.S(UiTheme.Selection);
        close.PointerExited += (_, _) => close.Background = UiTheme.S(UiTheme.SurfaceLight);
        close.Click += (_, _) => Close();
        Grid.SetColumn(close, 1);
        actions.Children.Add(close);

        return actions;
    }

    private static Button BuildAccentButton(string text)
    {
        var button = new Button
        {
            Content = new TextBlock
            {
                Text = text,
                FontFamily = UiTheme.Font,
                FontSize = 13,
                FontWeight = FontWeight.SemiBold,
                Foreground = UiTheme.S(Colors.White)
            },
            Height = 42,
            Background = UiTheme.Accent(),
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(11),
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch,
            HorizontalContentAlignment = Avalonia.Layout.HorizontalAlignment.Center,
            VerticalContentAlignment = Avalonia.Layout.VerticalAlignment.Center,
            Cursor = new Cursor(StandardCursorType.Hand)
        };
        button.PointerEntered += (_, _) => button.Opacity = 0.88;
        button.PointerExited += (_, _) => button.Opacity = 1;
        return button;
    }

    private static TextBlock SectionLabel(string text) => new()
    {
        Text = text,
        FontFamily = UiTheme.Font,
        FontSize = 9.5,
        FontWeight = FontWeight.SemiBold,
        Foreground = UiTheme.S(UiTheme.Muted),
        Margin = new Thickness(0, 20, 0, 7)
    };

    // ------------------------------------------------------------------ Безопасный текст

    private string NameText => string.IsNullOrWhiteSpace(_profile.EffectiveName) ? "Без имени" : _profile.EffectiveName;

    private string HandleText => string.IsNullOrWhiteSpace(_profile.Username) ? "@неизвестно" : _profile.Handle;

    private string RoleText => string.IsNullOrWhiteSpace(_profile.Role) ? "User" : _profile.Role.Trim();

    private string StatusText => string.IsNullOrWhiteSpace(_profile.StatusText) ? "Не в сети" : _profile.StatusText;

    private string BioText => string.IsNullOrWhiteSpace(_profile.BioText) ? "Пока без описания." : _profile.BioText;
}
