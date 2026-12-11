using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;

namespace _18._11._26_client_CrossPlatform;

/// <summary>Локальный профиль сервера для демонстрационного рабочего пространства.</summary>
public sealed class ServerSettingsData
{
    public string Name { get; set; } = "Pulse Team";
    public string Tag { get; set; } = "TEAM";
    public string IconText { get; set; } = "PT";
    public string IconColor { get; set; } = "#1F8B74";
    public string BannerStart { get; set; } = "#1F8B74";
    public string BannerEnd { get; set; } = "#E9A04A";
    public List<string> Features { get; set; } = new() { "Автомод", "Приветствие", "Каналы сообщества" };
    public string Description { get; set; } = "Единое пространство команды: чат, задачи и спринты.";

    public ServerSettingsData Clone() => new()
    {
        Name = Name,
        Tag = Tag,
        IconText = IconText,
        IconColor = IconColor,
        BannerStart = BannerStart,
        BannerEnd = BannerEnd,
        Features = new List<string>(Features),
        Description = Description
    };
}

/// <summary>
/// Модальные настройки сервера: полное левое меню и правая область
/// «Профиль сервера» с названием, значком, баннером и особенностями.
/// </summary>
public sealed class ServerSettingsWindow : Window
{
    private readonly ServerSettingsData _draft;
    private readonly Action<ServerSettingsData> _onSave;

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

    private string _iconColor;
    private string _bannerStart;
    private string _bannerEnd;
    private Border _bannerPreview = null!;
    private Border _iconPreview = null!;
    private TextBlock _iconLetters = null!;
    private TextBlock _namePreview = null!;

    private static readonly (string Key, string Label)[] Sections =
    {
        ("profile", "Профиль сервера"),
        ("tag", "Тег сервера"),
        ("engagement", "Вовлечённость"),
        ("boosts", "Бонусы буста"),
        ("emoji", "Эмодзи"),
        ("stickers", "Стикеры"),
        ("soundboard", "Звуковая панель"),
        ("members", "Участники"),
        ("roles", "Роли"),
        ("invites", "Приглашения"),
        ("access", "Доступ"),
        ("integrations", "Интеграции"),
        ("apps", "Каталог приложений"),
        ("security", "Настройка безопасности"),
        ("audit", "Журнал аудита"),
        ("bans", "Баны"),
        ("automod", "Автомод"),
        ("community", "Включить сообщество"),
        ("template", "Шаблон сервера"),
        ("delete", "Удалить сервер")
    };

    public ServerSettingsWindow(ServerSettingsData data, string initialSection, Action<ServerSettingsData> onSave)
    {
        _draft = data.Clone();
        _onSave = onSave;
        _iconColor = _draft.IconColor;
        _bannerStart = _draft.BannerStart;
        _bannerEnd = _draft.BannerEnd;

        Title = "Настройки сервера · Pulse Chat";
        Width = 1020;
        Height = 710;
        MinWidth = 860;
        MinHeight = 600;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = UiTheme.S(UiTheme.Panel);
        RequestedThemeVariant = UiTheme.Variant;

        Content = BuildRoot();
        ShowSection(string.IsNullOrWhiteSpace(initialSection) ? "profile" : initialSection);
    }

    private Control BuildRoot()
    {
        var root = new Grid { RowDefinitions = new RowDefinitions("Auto,*,Auto"), Background = UiTheme.S(UiTheme.Panel) };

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
            Text = "НАСТРОЙКИ СЕРВЕРА",
            FontFamily = UiTheme.Font,
            FontSize = 10,
            FontWeight = FontWeight.Bold,
            Foreground = UiTheme.S(UiTheme.Violet)
        });
        headText.Children.Add(new TextBlock
        {
            Text = $"{_draft.Name} · рабочее пространство команды",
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

        var body = new Grid { ColumnDefinitions = new ColumnDefinitions("264,*") };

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
            if (key == "delete") button.Foreground = UiTheme.S(UiTheme.Error);
            _navButtons[key] = button;
            _nav.Children.Add(button);
        }
        navScroll.Content = _nav;
        body.Children.Add(navScroll);

        var right = new Grid { RowDefinitions = new RowDefinitions("Auto,*") };
        var rightHead = new Border { Padding = new Thickness(30, 22, 30, 6) };
        rightHead.Child = _notice;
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
            Text = "Изменения применяются к локальному пространству",
            FontFamily = UiTheme.Font,
            FontSize = 10,
            Foreground = UiTheme.S(UiTheme.Faint),
            VerticalAlignment = VerticalAlignment.Center
        });
        var cancel = SettingsKit.Ghost("Отмена");
        cancel.Click += (_, _) => Close();
        Grid.SetColumn(cancel, 1);
        footerGrid.Children.Add(cancel);
        var save = SettingsKit.Primary("Сохранить");
        save.Margin = new Thickness(8, 0, 0, 0);
        save.Click += (_, _) =>
        {
            _draft.IconColor = _iconColor;
            _draft.BannerStart = _bannerStart;
            _draft.BannerEnd = _bannerEnd;
            _onSave(_draft.Clone());
            AppLog.Info("server", $"Server settings saved: {_draft.Name} [{_draft.Tag}]");
            Close();
        };
        Grid.SetColumn(save, 2);
        footerGrid.Children.Add(save);
        footer.Child = footerGrid;
        Grid.SetRow(footer, 2);
        root.Children.Add(footer);

        return root;
    }

    /// <summary>Переход к разделу настроек сервера из выпадающего меню.</summary>
    public void Navigate(string key)
    {
        if (string.IsNullOrWhiteSpace(key)) return;
        ShowSection(key);
        Activate();
    }

    private void ShowSection(string key)
    {
        foreach (var (navKey, button) in _navButtons)
        {
            bool active = navKey == key;
            button.Background = UiTheme.S(active ? UiTheme.Selection : Colors.Transparent);
            button.Foreground = UiTheme.S(
                navKey == "delete" ? UiTheme.Error : active ? UiTheme.Text : UiTheme.Muted);
            button.FontWeight = active ? FontWeight.SemiBold : FontWeight.Normal;
        }

        _notice.IsVisible = false;
        _contentHost.Content = BuildSection(key);
    }

    private Control BuildSection(string key) => key switch
    {
        "profile" => ProfileSection(),
        "tag" => TagSection(),
        "engagement" => EngagementSection(),
        "boosts" => BoostSection(),
        "emoji" => EmojiSection(),
        "stickers" => StickersSection(),
        "soundboard" => SoundboardSection(),
        "members" => MembersSection(),
        "roles" => RolesSection(),
        "invites" => InvitesSection(),
        "access" => AccessSection(),
        "integrations" => IntegrationsSection(),
        "apps" => AppsSection(),
        "security" => SecuritySection(),
        "audit" => AuditSection(),
        "bans" => BansSection(),
        "automod" => AutomodSection(),
        "community" => CommunitySection(),
        "template" => TemplateSection(),
        "delete" => DeleteSection(),
        _ => ProfileSection()
    };

    private StackPanel Page(string title, string subtitle, params Control[] content)
    {
        var stack = new StackPanel();
        stack.Children.Add(SettingsKit.Eyebrow("Настройки сервера"));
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

    private Control ProfileSection()
    {
        _bannerPreview = new Border
        {
            Height = 104,
            CornerRadius = new CornerRadius(10),
            Background = UiTheme.Gradient(
                ProfilePalette.Parse(_bannerStart, UiTheme.Violet),
                ProfilePalette.Parse(_bannerEnd, UiTheme.Cyan))
        };

        _iconPreview = new Border
        {
            Width = 76,
            Height = 76,
            CornerRadius = new CornerRadius(22),
            Background = UiTheme.S(ProfilePalette.Parse(_iconColor, UiTheme.Violet)),
            Margin = new Thickness(16, -30, 0, 0),
            BorderBrush = UiTheme.S(UiTheme.Panel),
            BorderThickness = new Thickness(4),
            Child = _iconLetters = new TextBlock
            {
                Text = _draft.IconText,
                FontFamily = UiTheme.Font,
                FontSize = 28,
                FontWeight = FontWeight.Bold,
                Foreground = UiTheme.S(Colors.White),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }
        };

        var preview = new Grid();
        var previewStack = new StackPanel();
        previewStack.Children.Add(_bannerPreview);
        previewStack.Children.Add(_iconPreview);
        _namePreview = new TextBlock
        {
            Text = _draft.Name,
            FontFamily = UiTheme.Font,
            FontSize = 18,
            FontWeight = FontWeight.Bold,
            Foreground = UiTheme.S(UiTheme.Text),
            Margin = new Thickness(18, 8, 0, 0)
        };
        previewStack.Children.Add(_namePreview);
        previewStack.Children.Add(new TextBlock
        {
            Text = "Локальное пространство команды",
            FontFamily = UiTheme.Font,
            FontSize = 10.5,
            Foreground = UiTheme.S(UiTheme.Muted),
            Margin = new Thickness(18, 2, 0, 0)
        });
        preview.Children.Add(previewStack);

        var name = SettingsKit.Field("Название сервера", _draft.Name);
        name.TextChanged += (_, _) =>
        {
            _draft.Name = (name.Text ?? "").Trim();
            if (_namePreview is not null) _namePreview.Text = _draft.Name;
        };
        var tag = SettingsKit.Field("TEAM", _draft.Tag);
        tag.MaxLength = 6;
        tag.TextChanged += (_, _) => _draft.Tag = (tag.Text ?? "").Trim().ToUpperInvariant();

        var upload = SettingsKit.Ghost("Загрузить значок", 34);
        upload.Click += async (_, _) =>
        {
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Значок сервера",
                AllowMultiple = false,
                FileTypeFilter = new[] { FilePickerFileTypes.ImageAll }
            });
            if (files.Count == 0) return;
            try
            {
                await using var stream = await files[0].OpenReadAsync();
                var bitmap = new Bitmap(stream);
                _iconPreview.Background = UiTheme.S(UiTheme.Rail);
                _iconPreview.Child = new Image
                {
                    Source = bitmap,
                    Stretch = Stretch.UniformToFill,
                    Width = 68,
                    Height = 68
                };
                _iconLetters = null!;
                _notice.Text = $"Значок загружен: {files[0].Name}";
                _notice.IsVisible = true;
                AppLog.Info("server", $"Server icon uploaded: {files[0].Name}");
            }
            catch (Exception error)
            {
                AppLog.Error("server", "Failed to load server icon", error);
                _notice.Text = "Не удалось загрузить изображение";
                _notice.Foreground = UiTheme.S(UiTheme.Error);
                _notice.IsVisible = true;
            }
        };

        var nameRow = new Grid { ColumnDefinitions = new ColumnDefinitions("*,150") };
        nameRow.Children.Add(Labeled("Имя сервера", name));
        var tagLabeled = Labeled("Тег", tag);
        tagLabeled.Margin = new Thickness(10, 0, 0, 12);
        Grid.SetColumn(tagLabeled, 1);
        nameRow.Children.Add(tagLabeled);

        var colorRow = new WrapPanel { Margin = new Thickness(0, 2, 0, 8) };
        foreach (var color in new[] { "#1F8B74", "#57C9A4", "#D66C8A", "#EFC15E", "#7FBCE8", "#9B6BB5" })
        {
            var swatch = Swatch(color);
            swatch.Click += (_, _) =>
            {
                _iconColor = color;
                if (_iconLetters is not null) _iconPreview.Background = UiTheme.S(ProfilePalette.Parse(color, UiTheme.Violet));
            };
            colorRow.Children.Add(swatch);
        }

        var gradientRow = new WrapPanel { Margin = new Thickness(0, 2, 0, 8) };
        foreach (var pair in new[]
                 {
                     ("#1F8B74", "#57C9A4"), ("#1F8B74", "#E9A04A"),
                     ("#EFC15E", "#E5605C"), ("#7FBCE8", "#9B6BB5"),
                     ("#57C9A4", "#0B1315"), ("#D66C8A", "#1F8B74")
                 })
        {
            var swatch = new Button
            {
                Width = 54,
                Height = 28,
                Margin = new Thickness(0, 0, 8, 8),
                Background = UiTheme.Gradient(
                    ProfilePalette.Parse(pair.Item1, UiTheme.Violet),
                    ProfilePalette.Parse(pair.Item2, UiTheme.Cyan)),
                BorderBrush = UiTheme.S(UiTheme.Stroke),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(7),
                Cursor = new Cursor(StandardCursorType.Hand)
            };
            string first = pair.Item1;
            string second = pair.Item2;
            swatch.Click += (_, _) =>
            {
                _bannerStart = first;
                _bannerEnd = second;
                if (_bannerPreview is not null)
                    _bannerPreview.Background = UiTheme.Gradient(
                        ProfilePalette.Parse(first, UiTheme.Violet),
                        ProfilePalette.Parse(second, UiTheme.Cyan));
            };
            gradientRow.Children.Add(swatch);
        }

        var features = new WrapPanel();
        foreach (var feature in _draft.Features)
        {
            features.Children.Add(new Border
            {
                Background = UiTheme.S(UiTheme.Stroke),
                CornerRadius = new CornerRadius(999),
                Padding = new Thickness(10, 4),
                Margin = new Thickness(0, 0, 6, 6),
                Child = new TextBlock
                {
                    Text = feature,
                    FontFamily = UiTheme.Font,
                    FontSize = 10,
                    Foreground = UiTheme.S(UiTheme.Text)
                }
            });
        }

        var body = new StackPanel();
        body.Children.Add(preview);
        body.Children.Add(new Border { Height = 16 });
        body.Children.Add(SettingsKit.Eyebrow("Идентичность сервера"));
        body.Children.Add(nameRow);
        body.Children.Add(upload);
        body.Children.Add(new Border { Height = 14 });
        body.Children.Add(SettingsKit.Eyebrow("Значок · цвет"));
        body.Children.Add(colorRow);
        body.Children.Add(SettingsKit.Eyebrow("Баннер · градиент"));
        body.Children.Add(gradientRow);
        body.Children.Add(SettingsKit.Eyebrow("Особенности"));
        body.Children.Add(features);

        var saveInline = SettingsKit.Primary("Применить профиль");
        saveInline.HorizontalAlignment = HorizontalAlignment.Left;
        saveInline.Margin = new Thickness(0, 12, 0, 0);
        saveInline.Click += (_, _) =>
        {
            _draft.Name = (name.Text ?? "").Trim();
            _draft.Tag = (tag.Text ?? "").Trim().ToUpperInvariant();
            _draft.IconColor = _iconColor;
            _draft.BannerStart = _bannerStart;
            _draft.BannerEnd = _bannerEnd;
            _onSave(_draft.Clone());
            _notice.Text = "Профиль сервера обновлён";
            _notice.Foreground = UiTheme.S(UiTheme.Cyan);
            _notice.IsVisible = true;
            AppLog.Info("server", $"Server profile updated: {_draft.Name}");
        };
        body.Children.Add(saveInline);

        return Page("Профиль сервера", "Имя, значок, баннер и особенности пространства.", SettingsKit.Card(body));
    }

    private Button Swatch(string color) => new()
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

    private Control TagSection()
    {
        var body = new StackPanel();
        body.Children.Add(Labeled("Тег сервера", SettingsKit.Field("TEAM", _draft.Tag)));
        body.Children.Add(SettingsKit.Caption("Короткий тег показывается рядом с именем сервера в приглашениях и профиле."));
        return Page("Тег сервера", "Уникальный идентификатор пространства.", SettingsKit.Card(body));
    }

    private Control EngagementSection()
    {
        var grid = new WrapPanel();
        grid.Children.Add(Metric("Сообщений за неделю", "1 284", UiTheme.Violet));
        grid.Children.Add(Metric("Активных участников", "6", UiTheme.Cyan));
        grid.Children.Add(Metric("Задач закрыто", "3", UiTheme.Yellow));
        return Page("Вовлечённость", "Активность команды за последние 7 дней.",
            SettingsKit.Card(grid));
    }

    private static Border Metric(string label, string value, Color color)
    {
        var stack = new StackPanel();
        stack.Children.Add(new TextBlock
        {
            Text = label,
            FontFamily = UiTheme.Font,
            FontSize = 10,
            Foreground = UiTheme.S(UiTheme.Muted)
        });
        stack.Children.Add(new TextBlock
        {
            Text = value,
            FontFamily = UiTheme.Font,
            FontSize = 24,
            FontWeight = FontWeight.Bold,
            Foreground = UiTheme.S(color),
            Margin = new Thickness(0, 4, 0, 0)
        });
        return new Border
        {
            Width = 190,
            Margin = new Thickness(0, 0, 10, 10),
            Padding = new Thickness(14, 12),
            Background = UiTheme.S(UiTheme.Main),
            CornerRadius = new CornerRadius(9),
            Child = stack
        };
    }

    private Control BoostSection()
    {
        var body = new StackPanel();
        body.Children.Add(new TextBlock
        {
            Text = "Уровень 2",
            FontFamily = UiTheme.Font,
            FontSize = 24,
            FontWeight = FontWeight.Bold,
            Foreground = UiTheme.S(UiTheme.Violet)
        });
        body.Children.Add(SettingsKit.Caption("7 бустов · до следующего уровня осталось 3"));
        body.Children.Add(new Border { Height = 10 });
        body.Children.Add(new Slider { Minimum = 0, Maximum = 14, Value = 7, IsEnabled = false });
        body.Children.Add(SettingsKit.Toggle("Бонусы буста", "Улучшенное качество звука и больше эмодзи.", true));
        return Page("Бонусы буста", "Поддержка сервера и бонусы для участников.", SettingsKit.Card(body));
    }

    private Control EmojiSection()
    {
        var wrap = new WrapPanel();
        foreach (var emoji in new[] { "😀", "🚀", "🔥", "🎉", "💎", "🛠", "🌙", "⚡", "🐱", "🍕", "☕", "🎧" })
        {
            wrap.Children.Add(new Border
            {
                Width = 46,
                Height = 46,
                Margin = new Thickness(0, 0, 8, 8),
                Background = UiTheme.S(UiTheme.Main),
                CornerRadius = new CornerRadius(9),
                Child = new TextBlock
                {
                    Text = emoji,
                    FontSize = 20,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                }
            });
        }
        return Page("Эмодзи", "Наборы эмодзи, доступные участникам.", SettingsKit.Card(wrap));
    }

    private Control StickersSection()
    {
        var body = new StackPanel();
        body.Children.Add(SettingsKit.Toggle("Разрешить стикеры", "Участники могут отправлять стикеры в чат.", true));
        body.Children.Add(new Border { Height = 12 });
        body.Children.Add(SettingsKit.Caption("Загружено 4 стикера: маркер, щит, ракета, кот."));
        return Page("Стикеры", "Стикеры пространства и доступ к ним.", SettingsKit.Card(body));
    }

    private Control SoundboardSection()
    {
        var body = new StackPanel();
        foreach (var sound in new[] { "Вход в канал", "Уведомление", "Новая задача", "Фанфары" })
        {
            var row = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Margin = new Thickness(0, 5) };
            row.Children.Add(new TextBlock
            {
                Text = sound,
                FontFamily = UiTheme.Font,
                FontSize = 12,
                Foreground = UiTheme.S(UiTheme.Text),
                VerticalAlignment = VerticalAlignment.Center
            });
            var play = SettingsKit.Ghost("▶", 30);
            play.MinWidth = 40;
            play.Click += (_, _) => AppLog.Info("server", $"Soundboard preview: {sound}");
            Grid.SetColumn(play, 1);
            row.Children.Add(play);
            body.Children.Add(row);
        }
        return Page("Звуковая панель", "Звуки событий и быстрые эффекты.", SettingsKit.Card(body));
    }

    private Control MembersSection()
    {
        var body = new StackPanel();
        body.Children.Add(SettingsKit.Caption("6 участников · 2 онлайн · 1 не беспокоить"));
        body.Children.Add(new Border { Height = 8 });
        foreach (var (name, role) in new[]
                 {
                     ("Сундук", "Администратор"), ("Алиса Ким", "Оператор"),
                     ("Боб Орлов", "Участник"), ("Кэрол Найт", "Участник"),
                     ("Дэйв Смит", "Участник"), ("Эрин Ли", "Участник")
                 })
        {
            body.Children.Add(Row(name, role));
        }
        return Page("Участники", "Состав команды и роли.", SettingsKit.Card(body));
    }

    private Control RolesSection()
    {
        var body = new StackPanel();
        foreach (var (role, color) in new[]
                 {
                     ("Администратор", UiTheme.Error), ("Оператор", UiTheme.Violet),
                     ("Участник", UiTheme.Cyan), ("Гость", UiTheme.Faint)
                 })
        {
            var row = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), Margin = new Thickness(0, 5) };
            row.Children.Add(new Border
            {
                Width = 10, Height = 10, CornerRadius = new CornerRadius(5),
                Background = UiTheme.S(color), VerticalAlignment = VerticalAlignment.Center
            });
            var text = new TextBlock
            {
                Text = role, FontFamily = UiTheme.Font, FontSize = 12, FontWeight = FontWeight.SemiBold,
                Foreground = UiTheme.S(UiTheme.Text), Margin = new Thickness(10, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(text, 1);
            row.Children.Add(text);
            var count = new TextBlock
            {
                Text = role == "Администратор" ? "1" : role == "Оператор" ? "1" : role == "Участник" ? "4" : "0",
                FontFamily = UiTheme.Font, FontSize = 10, Foreground = UiTheme.S(UiTheme.Muted),
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(count, 2);
            row.Children.Add(count);
            body.Children.Add(row);
        }
        return Page("Роли", "Права и цветовые метки участников.", SettingsKit.Card(body));
    }

    private Control InvitesSection()
    {
        var body = new StackPanel();
        body.Children.Add(Labeled("Ссылка-приглашение", SettingsKit.Field("https://pulse.team/invite/SUNDUK", "https://pulse.team/invite/SUNDUK")));
        var copy = SettingsKit.Primary("Скопировать ссылку");
        copy.HorizontalAlignment = HorizontalAlignment.Left;
        copy.Click += async (_, _) =>
        {
            var top = TopLevel.GetTopLevel(this);
            if (top?.Clipboard is not null) await top.Clipboard.SetTextAsync("https://pulse.team/invite/SUNDUK");
            AppLog.Info("server", "Invite link copied");
            _notice.Text = "Ссылка скопирована";
            _notice.IsVisible = true;
        };
        body.Children.Add(copy);
        return Page("Приглашения", "Ссылки для новых участников.", SettingsKit.Card(body));
    }

    private Control AccessSection()
    {
        return Page("Доступ", "Кто может входить и что видеть.",
            SettingsKit.Card(new StackPanel
            {
                Children =
                {
                    SettingsKit.Toggle("Закрытый сервер", "Вход только по приглашению.", false),
                    new Border { Height = 8 },
                    SettingsKit.Toggle("Видимость в каталоге", "Показывать сервер в каталоге сообществ.", false),
                    new Border { Height = 8 },
                    SettingsKit.Toggle("Гостевой доступ", "Разрешить гостям читать общие каналы.", false)
                }
            }));
    }

    private Control IntegrationsSection()
    {
        return Page("Интеграции", "Внешние сервисы и вебхуки.",
            SettingsKit.Card(new StackPanel
            {
                Children =
                {
                    Row("GitHub", "Связь коммитов с задачами"),
                    Row("Figma", "Превью макетов в чате"),
                    Row("Notion", "Импорт задач спринта")
                }
            }));
    }

    private Control AppsSection()
    {
        return Page("Каталог приложений", "Полезные приложения для команды.",
            SettingsKit.Card(new StackPanel
            {
                Children =
                {
                    Row("Pulse Tasks", "Канбан и спринты"),
                    Row("Pulse Voice", "Голосовые комнаты"),
                    Row("Pulse Calendar", "События и встречи")
                }
            }));
    }

    private Control SecuritySection()
    {
        return Page("Настройка безопасности", "Защита сервера и правила входа.",
            SettingsKit.Card(new StackPanel
            {
                Children =
                {
                    SettingsKit.Toggle("Двухфакторная аутентификация", "Требовать 2FA для администраторов.", true),
                    new Border { Height = 8 },
                    SettingsKit.Toggle("Проверка новых устройств", "Уведомлять о входе с нового устройства.", true),
                    new Border { Height = 8 },
                    SettingsKit.Toggle("Автоматические баны", "Блокировать подозрительную активность.", false)
                }
            }));
    }

    private Control AuditSection()
    {
        var body = new StackPanel();
        foreach (var (who, action, time) in new[]
                 {
                     ("Сундук", "изменил(а) профиль сервера", "2 мин назад"),
                     ("Алиса Ким", "создала канал #релизы", "18 мин назад"),
                     ("Боб Орлов", "переместил задачу T-104", "42 мин назад"),
                     ("Кэрол Найт", "вошла в голосовой канал", "1 ч назад")
                 })
        {
            body.Children.Add(Row($"{who} · {action}", time));
        }
        return Page("Журнал аудита", "Последние действия администраторов и участников.", SettingsKit.Card(body));
    }

    private Control BansSection()
    {
        return Page("Баны", "Заблокированные участники.",
            SettingsKit.Card(new StackPanel
            {
                Children =
                {
                    SettingsKit.Caption("Заблокированных участников нет."),
                    new Border { Height = 8 },
                    SettingsKit.Hint("Баны применяются на уровне сервера и не удаляются автоматически.")
                }
            }));
    }

    private Control AutomodSection()
    {
        return Page("Автомод", "Автоматическая модерация сообщений.",
            SettingsKit.Card(new StackPanel
            {
                Children =
                {
                    SettingsKit.Toggle("Фильтр спама", "Удалять повторяющиеся сообщения.", true),
                    new Border { Height = 8 },
                    SettingsKit.Toggle("Фильтр ссылок", "Предупреждать о подозрительных ссылках.", true),
                    new Border { Height = 8 },
                    SettingsKit.Toggle("Фильтр капса", "Ограничивать сообщения из заглавных букв.", false)
                }
            }));
    }

    private Control CommunitySection()
    {
        var body = new StackPanel();
        body.Children.Add(SettingsKit.Toggle("Включить сообщество", "Открыть сервер для новых участников.", false));
        body.Children.Add(new Border { Height = 12 });
        body.Children.Add(SettingsKit.Caption("Сообщество добавляет правила, приветствие и каналы для новичков."));
        return Page("Включить сообщество", "Превратить сервер в открытое сообщество.", SettingsKit.Card(body));
    }

    private Control TemplateSection()
    {
        return Page("Шаблон сервера", "Сохранить структуру каналов и ролей как шаблон.",
            SettingsKit.Card(new StackPanel
            {
                Children =
                {
                    SettingsKit.Caption("Текущая структура: 2 категории, 4 текстовых и 2 голосовых канала."),
                    new Border { Height = 10 },
                    SettingsKit.Hint("Шаблон можно применить при создании нового пространства.")
                }
            }));
    }

    private Control DeleteSection()
    {
        var body = new StackPanel();
        body.Children.Add(new TextBlock
        {
            Text = "Удалить сервер",
            FontFamily = UiTheme.Font,
            FontSize = 16,
            FontWeight = FontWeight.Bold,
            Foreground = UiTheme.S(UiTheme.Error)
        });
        body.Children.Add(SettingsKit.Caption("Все каналы, сообщения и задачи будут удалены. Действие необратимо."));
        body.Children.Add(new Border { Height = 12 });
        var button = SettingsKit.Danger("Удалить сервер");
        button.HorizontalAlignment = HorizontalAlignment.Left;
        button.Click += (_, _) =>
        {
            _notice.Text = "Удаление отключено в демо-режиме. Событие записано в консоль.";
            _notice.Foreground = UiTheme.S(UiTheme.Error);
            _notice.IsVisible = true;
            AppLog.Warn("server", "Server deletion requested but disabled in demo");
        };
        body.Children.Add(button);
        return Page("Удалить сервер", "Необратимое действие для владельца.", SettingsKit.Card(body, UiTheme.DangerSurface));
    }

    private static Control Row(string title, string subtitle)
    {
        var stack = new StackPanel { Margin = new Thickness(0, 5) };
        stack.Children.Add(new TextBlock
        {
            Text = title,
            FontFamily = UiTheme.Font,
            FontSize = 12,
            FontWeight = FontWeight.SemiBold,
            Foreground = UiTheme.S(UiTheme.Text)
        });
        stack.Children.Add(new TextBlock
        {
            Text = subtitle,
            FontFamily = UiTheme.Font,
            FontSize = 10,
            Foreground = UiTheme.S(UiTheme.Muted),
            Margin = new Thickness(0, 2, 0, 0)
        });
        return stack;
    }
}
