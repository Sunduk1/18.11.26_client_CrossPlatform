using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace _18._11._26_client_CrossPlatform;

/// <summary>
/// Модальные настройки пользователя в стиле Discord: полное левое меню разделов,
/// правая область с содержанием, сохранение профиля и выход из аккаунта.
/// </summary>
public sealed class UserSettingsWindow : Window
{
    private readonly UserProfile _draft;
    private readonly Action<UserProfile> _onSave;
    private readonly Action<string, string> _onSaveEndpoint;
    private readonly Action<string, string> _onChangePassword;
    private readonly Action<UserPresence> _onPresence;
    private readonly Action<AppTheme> _onTheme;
    private readonly Action _onLogout;
    private readonly string _host;
    private readonly int _port;
    private UserPresence _presence;

    private readonly ContentControl _contentHost = new();
    private readonly StackPanel _nav = new();
    private readonly Dictionary<string, Button> _navButtons = new();
    private readonly TextBlock _notice = new()
    {
        FontFamily = UiTheme.Font,
        FontSize = 10.5,
        Foreground = UiTheme.S(UiTheme.Cyan),
        Margin = new Thickness(0, 4, 0, 8),
        IsVisible = false
    };

    private string _section = "account";
    private string _accent;
    private string _banner;
    private Border _accentPreview = null!;
    private TextBlock _namePreview = null!;

    private static readonly (string Key, string Label)[] Sections =
    {
        ("account", "Мой аккаунт"),
        ("profile", "Профиль"),
        ("appearance", "Внешний вид"),
        ("notifications", "Уведомления"),
        ("privacy", "Конфиденциальность"),
        ("security", "Пароль и безопасность"),
        ("system", "Подключение к серверу")
    };

    public UserSettingsWindow(
        UserProfile profile,
        string host,
        int port,
        UserPresence presence,
        string initialSection,
        Action<UserProfile> onSave,
        Action<string, string> onSaveEndpoint,
        Action<string, string> onChangePassword,
        Action<UserPresence> onPresence,
        Action<AppTheme> onTheme,
        Action onLogout)
    {
        _draft = profile.Clone();
        _host = host;
        _port = port;
        _presence = presence;
        _onSave = onSave;
        _onSaveEndpoint = onSaveEndpoint;
        _onChangePassword = onChangePassword;
        _onPresence = onPresence;
        _onTheme = onTheme;
        _onLogout = onLogout;
        _accent = _draft.AccentColor;
        _banner = _draft.BannerColor;

        Title = "Настройки пользователя · Pulse Chat";
        Width = 1000;
        Height = 700;
        MinWidth = 840;
        MinHeight = 600;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = UiTheme.S(UiTheme.Panel);
        RequestedThemeVariant = UiTheme.Variant;

        Content = BuildRoot();
        ShowSection(string.IsNullOrWhiteSpace(initialSection) ? "account" : initialSection);
    }

    private Control BuildRoot()
    {
        _nav.Children.Clear();
        _navButtons.Clear();
        var root = new Grid { RowDefinitions = new RowDefinitions("Auto,*,Auto"), Background = UiTheme.S(UiTheme.Panel) };

        // Шапка
        var head = new Border
        {
            Background = UiTheme.S(UiTheme.Rail),
            BorderBrush = UiTheme.S(UiTheme.Stroke),
            BorderThickness = new Thickness(0, 0, 0, 1),
            Padding = new Thickness(24, 14)
        };
        var headGrid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        var headText = new StackPanel();
        headText.Children.Add(new TextBlock
        {
            Text = "НАСТРОЙКИ",
            FontFamily = UiTheme.Font,
            FontSize = 10,
            FontWeight = FontWeight.Bold,
            Foreground = UiTheme.S(UiTheme.Violet)
        });
        headText.Children.Add(new TextBlock
        {
            Text = "Личное пространство и параметры аккаунта",
            FontFamily = UiTheme.Font,
            FontSize = 17,
            FontWeight = FontWeight.Bold,
            Foreground = UiTheme.S(UiTheme.Text),
            Margin = new Thickness(0, 2, 0, 0)
        });
        headGrid.Children.Add(headText);

        var close = new Button
        {
            Content = "✕",
            Width = 34,
            Height = 34,
            FontFamily = UiTheme.Font,
            FontSize = 14,
            Foreground = UiTheme.S(UiTheme.Muted),
            Background = UiTheme.S(0, 0, 0, 0),
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(7),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            Cursor = new Cursor(StandardCursorType.Hand)
        };
        ToolTip.SetTip(close, "Закрыть");
        close.Click += (_, _) => Close();
        Grid.SetColumn(close, 1);
        headGrid.Children.Add(close);
        head.Child = headGrid;
        root.Children.Add(head);

        // Тело
        var body = new Grid { ColumnDefinitions = new ColumnDefinitions("252,*") };

        var navScroll = new ScrollViewer
        {
            Background = UiTheme.S(UiTheme.Panel),
            BorderBrush = UiTheme.S(UiTheme.Stroke),
            BorderThickness = new Thickness(0, 0, 1, 0),
            VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled
        };
        _nav.Margin = new Thickness(10, 12, 10, 12);
        foreach (var (key, label) in Sections)
        {
            var button = SettingsKit.Nav(label, () => ShowSection(key));
            _navButtons[key] = button;
            _nav.Children.Add(button);
        }
        _nav.Children.Add(new Border { Height = 1, Background = UiTheme.S(UiTheme.Stroke), Margin = new Thickness(8, 10, 8, 10) });
        var logout = SettingsKit.Nav("Выйти", RequestLogout);
        logout.Foreground = UiTheme.S(UiTheme.Error);
        _nav.Children.Add(logout);
        navScroll.Content = _nav;
        body.Children.Add(navScroll);

        var right = new Grid { RowDefinitions = new RowDefinitions("Auto,*") };
        var rightHead = new Border { Padding = new Thickness(30, 22, 30, 6) };
        var headStack = new StackPanel();
        _notice.Foreground = UiTheme.S(UiTheme.Cyan);
        headStack.Children.Add(_notice);
        rightHead.Child = headStack;
        right.Children.Add(rightHead);

        var scroll = new ScrollViewer
        {
            Content = _contentHost,
            Padding = new Thickness(30, 0, 30, 30),
            VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled
        };
        Grid.SetRow(scroll, 1);
        right.Children.Add(scroll);
        Grid.SetColumn(right, 1);
        body.Children.Add(right);

        Grid.SetRow(body, 1);
        root.Children.Add(body);

        // Футер
        var footer = new Border
        {
            Background = UiTheme.S(UiTheme.Rail),
            BorderBrush = UiTheme.S(UiTheme.Stroke),
            BorderThickness = new Thickness(0, 1, 0, 0),
            Padding = new Thickness(24, 12)
        };
        var footerGrid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto") };
        footerGrid.Children.Add(new TextBlock
        {
            Text = "Изменения профиля сохраняются на сервере команды",
            FontFamily = UiTheme.Font,
            FontSize = 10,
            Foreground = UiTheme.S(UiTheme.Faint),
            VerticalAlignment = VerticalAlignment.Center
        });
        var done = SettingsKit.Primary("Готово");
        done.Click += (_, _) => Close();
        Grid.SetColumn(done, 2);
        footerGrid.Children.Add(done);
        footer.Child = footerGrid;
        Grid.SetRow(footer, 2);
        root.Children.Add(footer);

        return root;
    }

    /// <summary>Переход к разделу настроек из меню сервера или профиля.</summary>
    public void Navigate(string key)
    {
        if (string.IsNullOrWhiteSpace(key)) return;
        ShowSection(key);
        Activate();
    }

    private void ShowSection(string key)
    {
        _section = key;
        foreach (var (navKey, button) in _navButtons)
        {
            bool active = navKey == key;
            button.Background = UiTheme.S(active ? UiTheme.Selection : Colors.Transparent);
            button.Foreground = UiTheme.S(active ? UiTheme.Text : UiTheme.Muted);
            button.FontWeight = active ? FontWeight.SemiBold : FontWeight.Normal;
        }

        _notice.IsVisible = false;
        _contentHost.Content = BuildSection(key);
    }

    private Control BuildSection(string key) => key switch
    {
        "account" => AccountSection(),
        "notifications" => NotificationsSection(),
        "profile" => ProfileSection(),
        "privacy" => PrivacySection(),
        "security" => SecuritySection(),
        "appearance" => AppearanceSection(),
        "system" => SystemSection(),
        _ => AccountSection()
    };

    private StackPanel Page(string title, string subtitle, params Control[] content)
    {
        var stack = new StackPanel();
        stack.Children.Add(SettingsKit.Eyebrow("Настройки пользователя"));
        stack.Children.Add(SettingsKit.Title(title));
        stack.Children.Add(SettingsKit.Caption(subtitle));
        stack.Children.Add(new Border { Height = 12 });
        foreach (var control in content) stack.Children.Add(control);
        return stack;
    }

    private Control Labeled(string label, Control field)
    {
        var stack = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
        stack.Children.Add(new TextBlock
        {
            Text = label.ToUpperInvariant(),
            FontFamily = UiTheme.Font,
            FontSize = 9,
            FontWeight = FontWeight.SemiBold,
            Foreground = UiTheme.S(UiTheme.Faint),
            Margin = new Thickness(0, 0, 0, 5)
        });
        stack.Children.Add(field);
        return stack;
    }

    private static Border Badge(string text, Color color)
    {
        return new Border
        {
            Background = UiTheme.S(40, color.R, color.G, color.B),
            BorderBrush = UiTheme.S(color),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(999),
            Padding = new Thickness(9, 3),
            HorizontalAlignment = HorizontalAlignment.Left,
            Child = new TextBlock
            {
                Text = text,
                FontFamily = UiTheme.Font,
                FontSize = 9.5,
                FontWeight = FontWeight.SemiBold,
                Foreground = UiTheme.S(color)
            }
        };
    }

    private Control AccountSection()
    {
        var identity = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
        identity.Children.Add(UiTheme.Avatar(_draft, 72));
        var text = new StackPanel { Margin = new Thickness(16, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        text.Children.Add(new TextBlock
        {
            Text = _draft.EffectiveName,
            FontFamily = UiTheme.Font,
            FontSize = 19,
            FontWeight = FontWeight.Bold,
            Foreground = UiTheme.S(UiTheme.Text)
        });
        text.Children.Add(new TextBlock
        {
            Text = $"{_draft.Handle} · {(string.IsNullOrWhiteSpace(_draft.Role) ? "Участник" : _draft.Role == "Admin" ? "Администратор" : "Участник")}",
            FontFamily = UiTheme.Font,
            FontSize = 11,
            Foreground = UiTheme.S(UiTheme.Muted),
            Margin = new Thickness(0, 3, 0, 0)
        });
        text.Children.Add(new Border
        {
            Margin = new Thickness(0, 7, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Left,
            Child = Badge("Аккаунт активен", UiTheme.Cyan)
        });
        Grid.SetColumn(text, 1);
        identity.Children.Add(text);

        var shortcuts = new StackPanel();
        shortcuts.Children.Add(SettingsKit.Eyebrow("Быстрые действия"));
        shortcuts.Children.Add(SettingsKit.Caption("Профиль, оформление и подключение к серверу команды."));
        shortcuts.Children.Add(new Border { Height = 10 });

        var editProfile = SettingsKit.Primary("Изменить профиль");
        editProfile.HorizontalAlignment = HorizontalAlignment.Left;
        editProfile.Margin = new Thickness(0, 0, 0, 8);
        editProfile.Click += (_, _) => ShowSection("profile");
        shortcuts.Children.Add(editProfile);

        var appearance = SettingsKit.Ghost("Настроить внешний вид", 34);
        appearance.HorizontalAlignment = HorizontalAlignment.Left;
        appearance.Margin = new Thickness(0, 0, 0, 8);
        appearance.Click += (_, _) => ShowSection("appearance");
        shortcuts.Children.Add(appearance);

        var connection = SettingsKit.Ghost("Подключение к серверу", 34);
        connection.HorizontalAlignment = HorizontalAlignment.Left;
        connection.Click += (_, _) => ShowSection("system");
        shortcuts.Children.Add(connection);

        return Page("Мой аккаунт",
            "Базовые данные и быстрый доступ к настройкам.",
            SettingsKit.Card(identity),
            new Border { Height = 14 },
            SettingsKit.Card(shortcuts));
    }

    private Control ProfileSection()
    {
        _namePreview = new TextBlock
        {
            Text = _draft.EffectiveName,
            FontFamily = UiTheme.Font,
            FontSize = 17,
            FontWeight = FontWeight.Bold,
            Foreground = UiTheme.S(UiTheme.Text)
        };
        _accentPreview = new Border
        {
            Height = 78,
            CornerRadius = new CornerRadius(10),
            Background = UiTheme.Gradient(
                ProfilePalette.Parse(_accent, UiTheme.Violet),
                ProfilePalette.Parse(_banner, UiTheme.Blue))
        };

        var previewRow = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
        previewRow.Children.Add(UiTheme.Avatar(_draft, 60));
        var previewText = new StackPanel { Margin = new Thickness(14, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        previewText.Children.Add(_namePreview);
        previewText.Children.Add(new TextBlock
        {
            Text = _draft.Handle,
            FontFamily = UiTheme.Font,
            FontSize = 10.5,
            Foreground = UiTheme.S(UiTheme.Muted),
            Margin = new Thickness(0, 2, 0, 0)
        });
        Grid.SetColumn(previewText, 1);
        previewRow.Children.Add(previewText);

        var preview = new StackPanel();
        preview.Children.Add(_accentPreview);
        preview.Children.Add(new Border { Height = 12 });
        preview.Children.Add(previewRow);

        var name = SettingsKit.Field("Отображаемое имя", _draft.DisplayName);
        var status = SettingsKit.Field("Например: 💻 Работаю над спринтом", _draft.CustomStatus);
        var bio = SettingsKit.Field("Пара слов о себе", _draft.Bio);
        bio.Height = 74;
        bio.TextWrapping = TextWrapping.Wrap;
        bio.AcceptsReturn = true;

        var presence = new ComboBox
        {
            ItemsSource = new[] { "🟢 В сети", "🔴 Не беспокоить", "⚫ Невидимка" },
            SelectedIndex = _presence switch
            {
                UserPresence.DoNotDisturb => 1,
                UserPresence.Offline => 2,
                _ => 0
            },
            Height = 40,
            HorizontalAlignment = HorizontalAlignment.Stretch
        };
        presence.SelectionChanged += (_, _) =>
        {
            _presence = presence.SelectedIndex switch
            {
                1 => UserPresence.DoNotDisturb,
                2 => UserPresence.Offline,
                _ => UserPresence.Online
            };
            _onPresence(_presence);
            Notice($"Статус изменён: {(_presence == UserPresence.DoNotDisturb ? "Не беспокоить" : _presence == UserPresence.Offline ? "Невидимка" : "В сети")}");
        };

        var emoji = SettingsKit.Field("Эмодзи-аватар, например 🚀", _draft.AvatarEmoji);
        var nameAndEmoji = new Grid { ColumnDefinitions = new ColumnDefinitions("*,120") };
        nameAndEmoji.Children.Add(Labeled("Отображаемое имя", name));
        Grid.SetColumn(emoji, 1);
        var emojiLabeled = Labeled("Аватар", emoji);
        emojiLabeled.Margin = new Thickness(10, 0, 0, 12);
        nameAndEmoji.Children.Add(emojiLabeled);

        var accentRow = new WrapPanel { Margin = new Thickness(0, 2, 0, 8) };
        foreach (var color in ProfilePalette.AccentColors)
        {
            var swatch = Swatch(color);
            swatch.Click += (_, _) => { _accent = color; RefreshPreview(); };
            accentRow.Children.Add(swatch);
        }

        var bannerRow = new WrapPanel { Margin = new Thickness(0, 2, 0, 8) };
        foreach (var color in ProfilePalette.BannerColors)
        {
            var swatch = Swatch(color);
            swatch.Click += (_, _) => { _banner = color; RefreshPreview(); };
            bannerRow.Children.Add(swatch);
        }

        var save = SettingsKit.Primary("Сохранить профиль");
        save.HorizontalAlignment = HorizontalAlignment.Left;
        save.Click += (_, _) =>
        {
            _draft.DisplayName = (name.Text ?? "").Trim();
            _draft.CustomStatus = (status.Text ?? "").Trim();
            _draft.Bio = (bio.Text ?? "").Trim();
            _draft.AvatarEmoji = (emoji.Text ?? "").Trim();
            _draft.AccentColor = _accent;
            _draft.BannerColor = _banner;
            _onSave(_draft.Clone());
            if (_namePreview is not null) _namePreview.Text = _draft.EffectiveName;
            Notice("Профиль сохранён и отправлен команде.");
        };

        var body = new StackPanel();
        body.Children.Add(SettingsKit.Eyebrow("Предпросмотр карточки"));
        body.Children.Add(preview);
        body.Children.Add(new Border { Height = 14 });
        body.Children.Add(nameAndEmoji);
        body.Children.Add(Labeled("Статус присутствия", presence));
        body.Children.Add(Labeled("Статус", status));
        body.Children.Add(Labeled("О себе", bio));
        body.Children.Add(SettingsKit.Eyebrow("Акцентный цвет"));
        body.Children.Add(accentRow);
        body.Children.Add(SettingsKit.Eyebrow("Цвет баннера"));
        body.Children.Add(bannerRow);
        body.Children.Add(new Border { Height = 6 });
        body.Children.Add(save);

        return Page("Профиль", "Так вас видят участники команды в чате и на доске.", SettingsKit.Card(body));
    }

    private Button Swatch(string color)
    {
        return new Button
        {
            Width = 30,
            Height = 30,
            Margin = new Thickness(0, 0, 8, 8),
            Background = UiTheme.S(ProfilePalette.Parse(color, UiTheme.Violet)),
            BorderBrush = UiTheme.S(UiTheme.Stroke),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Cursor = new Cursor(StandardCursorType.Hand)
        };
    }

    private void RefreshPreview()
    {
        if (_accentPreview is null) return;
        _accentPreview.Background = UiTheme.Gradient(
            ProfilePalette.Parse(_accent, UiTheme.Violet),
            ProfilePalette.Parse(_banner, UiTheme.Blue));
    }

    private Control PrivacySection()
    {
        var personal = new StackPanel();
        personal.Children.Add(SettingsKit.Eyebrow("Личные сообщения"));
        personal.Children.Add(SettingsKit.Caption(
            "Личные диалоги и друзья открываются из значка Pulse в левой панели. Переписка хранится отдельно от пространств и каналов и доступна только двум собеседникам."));
        personal.Children.Add(new Border { Height = 10 });
        personal.Children.Add(SettingsKit.Caption(
            "Личное пространство — это отдельное рабочее пространство, доступное только вам. Для совместной работы пригласите коллег в командное пространство через меню пространства."));

        var visibility = new StackPanel();
        visibility.Children.Add(SettingsKit.Eyebrow("Что видят участники"));
        visibility.Children.Add(SettingsKit.Caption(
            "Имя, статус присутствия, аватар и роль видны участникам ваших пространств. Пароль и служебные данные не передаются."));
        visibility.Children.Add(new Border { Height = 10 });
        visibility.Children.Add(SettingsKit.Caption(
            "Список участников сервера доступен в правой панели и в меню пространства."));

        return Page("Конфиденциальность",
            "Личные чаты, видимость профиля и состав пространств.",
            SettingsKit.Card(personal),
            new Border { Height = 14 },
            SettingsKit.Card(visibility));
    }

    private Control SecuritySection()
    {
        var status = new StackPanel();
        status.Children.Add(SettingsKit.Eyebrow("Учётная запись"));
        status.Children.Add(new TextBlock
        {
            Text = _draft.EffectiveName,
            FontFamily = UiTheme.Font,
            FontSize = 15,
            FontWeight = FontWeight.Bold,
            Foreground = UiTheme.S(UiTheme.Text)
        });
        status.Children.Add(SettingsKit.Caption(
            $"Логин: {_draft.Handle}. Пароль хранится на сервере команды и не передаётся другим участникам."));
        status.Children.Add(new Border { Height = 10 });
        status.Children.Add(Badge(string.IsNullOrWhiteSpace(_draft.Role) || _draft.Role != "Admin" ? "Участник" : "Администратор", UiTheme.Cyan));

        var password = new StackPanel();
        password.Children.Add(SettingsKit.Eyebrow("Смена пароля"));
        password.Children.Add(SettingsKit.Caption("После смены пароля используйте его при следующем входе."));
        password.Children.Add(new Border { Height = 10 });
        var current = SettingsKit.Field("Текущий пароль");
        current.PasswordChar = '•';
        var next = SettingsKit.Field("Новый пароль");
        next.PasswordChar = '•';
        password.Children.Add(Labeled("Текущий пароль", current));
        password.Children.Add(Labeled("Новый пароль", next));
        var change = SettingsKit.Primary("Изменить пароль");
        change.HorizontalAlignment = HorizontalAlignment.Left;
        change.Click += (_, _) =>
        {
            if ((current.Text ?? "").Length < 1 || (next.Text ?? "").Length < 4)
            {
                Notice("Пароль слишком короткий или не заполнен.", true);
                return;
            }
            _onChangePassword((current.Text ?? "").Trim(), (next.Text ?? "").Trim());
            current.Text = "";
            next.Text = "";
            Notice("Запрос на смену пароля отправлен. Ответ — в консоли.");
        };
        password.Children.Add(change);

        return Page("Пароль и безопасность",
            "Смена пароля и статус учётной записи.",
            SettingsKit.Card(status),
            new Border { Height = 14 },
            SettingsKit.Card(password));
    }

    private Control NotificationsSection()
    {
        var body = new StackPanel();
        body.Children.Add(SettingsKit.Toggle("Уведомления на рабочем столе", "Показывать всплывающие уведомления о новых сообщениях.", true));
        body.Children.Add(new Border { Height = 8 });
        body.Children.Add(SettingsKit.Toggle("Звук уведомлений", "Проигрывать короткий сигнал при упоминании.", true));
        body.Children.Add(new Border { Height = 8 });
        body.Children.Add(SettingsKit.Toggle("Уведомлять о всех сообщениях", "Иначе — только упоминания и личные сообщения.", false));
        body.Children.Add(new Border { Height = 8 });
        body.Children.Add(SettingsKit.Toggle("Счётчик непрочитанных на значке", "Показывать число непрочитанных в панели задач.", true));

        var level = new ComboBox
        {
            ItemsSource = new[] { "Все сообщения", "Только упоминания", "Ничего" },
            SelectedIndex = 1,
            Height = 38,
            HorizontalAlignment = HorizontalAlignment.Stretch
        };
        level.SelectionChanged += (_, _) => Notice("Настройки уведомлений обновлены");

        var quiet = new StackPanel();
        quiet.Children.Add(SettingsKit.Eyebrow("Расписание тишины"));
        quiet.Children.Add(SettingsKit.Caption("Отключить звук и всплывающие уведомления в заданные часы."));
        quiet.Children.Add(Labeled("Режим уведомлений", level));
        quiet.Children.Add(SettingsKit.Toggle("Не беспокоить с 23:00 до 08:00", "Уведомления будут приходить без звука.", false));

        return Page("Уведомления",
            "Всплывающие сообщения, звуки и режим тишины.",
            SettingsKit.Card(body),
            new Border { Height = 14 },
            SettingsKit.Card(quiet));
    }

    private Control AppearanceSection()
    {
        var body = new StackPanel();
        body.Children.Add(SettingsKit.Eyebrow("Тема оформления"));
        body.Children.Add(SettingsKit.Caption(
            "Выберите чёрную, белую или фирменную тему. Изменение применяется сразу и сохраняется на этом устройстве."));
        body.Children.Add(new Border { Height = 12 });

        var row = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var theme in new[] { AppTheme.Dark, AppTheme.Light, AppTheme.Accent })
        {
            var card = ThemeCard(theme);
            card.Margin = new Thickness(0, 0, 12, 0);
            row.Children.Add(card);
        }
        body.Children.Add(row);
        body.Children.Add(new Border { Height = 12 });
        body.Children.Add(SettingsKit.Hint(
            "Тема влияет на панели, сообщения, доску задач и окна настроек. Выбранный вариант подсвечен рамкой."));

        return Page("Внешний вид", "Оформление интерфейса и читаемость.", SettingsKit.Card(body));
    }

    private Button ThemeCard(AppTheme theme)
    {
        bool active = UiTheme.Current == theme;
        (Color Page, Color Rail, Color Accent, Color Text) palette = theme switch
        {
            AppTheme.Light => (Color.FromRgb(244, 248, 246), Color.FromRgb(255, 255, 255), Color.FromRgb(20, 122, 100), Color.FromRgb(23, 38, 34)),
            AppTheme.Accent => (Color.FromRgb(16, 66, 58), Color.FromRgb(13, 55, 48), Color.FromRgb(45, 190, 153), Color.FromRgb(234, 252, 245)),
            _ => (Color.FromRgb(24, 42, 46), Color.FromRgb(20, 34, 38), Color.FromRgb(31, 139, 116), Color.FromRgb(236, 245, 242))
        };

        var previewGrid = new Grid { ColumnDefinitions = new ColumnDefinitions("26,*") };
        previewGrid.Children.Add(new Border { Background = UiTheme.S(palette.Accent) });

        var previewBody = new StackPanel { Margin = new Thickness(8) };
        previewBody.Children.Add(new Border
        {
            Height = 10,
            Width = 56,
            CornerRadius = new CornerRadius(3),
            Background = UiTheme.S(palette.Text, 180),
            HorizontalAlignment = HorizontalAlignment.Left
        });
        previewBody.Children.Add(new Border
        {
            Height = 22,
            CornerRadius = new CornerRadius(5),
            Background = UiTheme.S(palette.Rail),
            Margin = new Thickness(0, 8, 0, 0)
        });
        previewBody.Children.Add(new Border
        {
            Height = 14,
            Width = 74,
            CornerRadius = new CornerRadius(4),
            Background = UiTheme.S(palette.Accent, 190),
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(0, 6, 0, 0)
        });
        Grid.SetColumn(previewBody, 1);
        previewGrid.Children.Add(previewBody);

        var preview = new Border
        {
            Height = 86,
            CornerRadius = new CornerRadius(8),
            Background = UiTheme.S(palette.Page),
            BorderBrush = UiTheme.S(palette.Accent, 90),
            BorderThickness = new Thickness(1),
            ClipToBounds = true,
            Child = previewGrid
        };

        var label = new TextBlock
        {
            Text = UiTheme.Label(theme),
            FontFamily = UiTheme.Font,
            FontSize = 12.5,
            FontWeight = FontWeight.SemiBold,
            Foreground = UiTheme.S(UiTheme.Text),
            Margin = new Thickness(0, 9, 0, 0)
        };
        var state = new TextBlock
        {
            Text = active ? "Выбрана" : "Нажмите, чтобы применить",
            FontFamily = UiTheme.Font,
            FontSize = 9.5,
            Foreground = UiTheme.S(active ? UiTheme.Cyan : UiTheme.Faint),
            Margin = new Thickness(0, 2, 0, 0)
        };

        var content = new StackPanel
        {
            Children = { preview, label, state }
        };

        var button = new Button
        {
            Width = 196,
            Padding = new Thickness(8),
            Background = UiTheme.S(active ? UiTheme.Selection : UiTheme.Surface),
            BorderBrush = UiTheme.S(active ? UiTheme.Violet : UiTheme.Stroke),
            BorderThickness = new Thickness(active ? 2 : 1),
            CornerRadius = new CornerRadius(10),
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            Content = content,
            Cursor = new Cursor(StandardCursorType.Hand)
        };
        button.Click += (_, _) =>
        {
            if (UiTheme.Current == theme) return;
            _onTheme(theme);
            ApplyThemeLocally();
        };
        return button;
    }

    private void ApplyThemeLocally()
    {
        RequestedThemeVariant = UiTheme.Variant;
        Background = UiTheme.S(UiTheme.Panel);
        Content = BuildRoot();
        ShowSection("appearance");
    }

    private Control SystemSection()
    {
        var host = SettingsKit.Field("127.0.0.1", _host);
        var port = SettingsKit.Field("5000", _port.ToString());
        var endpoint = new Grid { ColumnDefinitions = new ColumnDefinitions("2*,1*") };
        endpoint.Children.Add(Labeled("Хост / IP", host));
        var portLabeled = Labeled("Порт", port);
        portLabeled.Margin = new Thickness(10, 0, 0, 12);
        Grid.SetColumn(portLabeled, 1);
        endpoint.Children.Add(portLabeled);

        var save = SettingsKit.Primary("Сохранить подключение");
        save.HorizontalAlignment = HorizontalAlignment.Left;
        save.Click += (_, _) =>
        {
            _onSaveEndpoint(host.Text ?? "127.0.0.1", port.Text ?? "5000");
            Notice("Адрес сервера сохранён. Он применится при следующем входе.");
        };

        var body = new StackPanel();
        body.Children.Add(SettingsKit.Eyebrow("Подключение к серверу"));
        body.Children.Add(SettingsKit.Caption("Используется TCP-канал Pulse. Адрес хранится локально."));
        body.Children.Add(new Border { Height = 10 });
        body.Children.Add(endpoint);
        body.Children.Add(save);

        return Page("Подключение к серверу", "Адрес сервера команды, к которому подключается приложение.", SettingsKit.Card(body));
    }

    private void RequestLogout()
    {
        _onLogout();
        Close();
    }

    private void Notice(string text, bool isError = false)
    {
        _notice.Text = text;
        _notice.Foreground = UiTheme.S(isError ? UiTheme.Error : UiTheme.Cyan);
        _notice.IsVisible = true;
    }
}
