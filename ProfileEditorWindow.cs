using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace _18._11._26_client_CrossPlatform;

/// <summary>
/// Конструктор профиля в стиле Discord: слева живой предпросмотр карточки,
/// справа редактор с быстрыми статусами, эмодзи-аватаром и цветами темы.
/// </summary>
public sealed class ProfileEditorWindow : Window
{
    private readonly Action<UserProfile> _onSave;
    private readonly UserProfile _initial;
    private UserProfile _draft;

    private readonly StackPanel _previewStack = new();
    private readonly List<(Button Button, string? Value)> _avatarSwatches = new();
    private readonly List<(Button Button, string Value)> _accentSwatches = new();
    private readonly List<(Button Button, string Value)> _bannerSwatches = new();

    private TextBox _nameBox = null!;
    private TextBox _statusBox = null!;
    private TextBox _bioBox = null!;
    private TextBlock _bioCounter = null!;

    public ProfileEditorWindow(UserProfile profile, Action<UserProfile> onSave)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(onSave);

        _onSave = onSave;
        _initial = profile.Clone();
        _draft = profile.Clone();

        Title = "Конструктор профиля · Pulse Chat";
        Width = 900;
        Height = 660;
        MinWidth = 760;
        MinHeight = 580;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        RequestedThemeVariant = UiTheme.Variant;
        Background = UiTheme.WindowBackground();

        Content = BuildRoot();
        RefreshSwatchSelection();
        RefreshPreview();
    }

    // ------------------------------------------------------------------ Каркас окна

    private Control BuildRoot()
    {
        var root = new Grid { RowDefinitions = new RowDefinitions("Auto,*,Auto") };

        root.Children.Add(BuildHeader());

        var body = new Grid { ColumnDefinitions = new ColumnDefinitions("340,*") };

        var left = new StackPanel { Margin = new Thickness(24, 18, 10, 18) };
        left.Children.Add(FieldLabel("ПРЕДПРОСМОТР"));
        left.Children.Add(BuildPreviewCard());
        body.Children.Add(left);

        var editor = new ScrollViewer
        {
            Content = BuildEditor(),
            Margin = new Thickness(0),
            Background = UiTheme.S(UiTheme.Surface),
            BorderBrush = UiTheme.S(UiTheme.Stroke),
            BorderThickness = new Thickness(0, 0, 0, 0),
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
        };
        Grid.SetColumn(editor, 1);
        body.Children.Add(editor);

        Grid.SetRow(body, 1);
        root.Children.Add(body);

        var footer = BuildFooter();
        Grid.SetRow(footer, 2);
        root.Children.Add(footer);

        return root;
    }

    private static Control BuildHeader()
    {
        var stack = new StackPanel();
        stack.Children.Add(new TextBlock
        {
            Text = "КОНСТРУКТОР ПРОФИЛЯ",
            FontFamily = UiTheme.MonoFont,
            FontSize = 15,
            FontWeight = FontWeight.Bold,
            Foreground = UiTheme.S(UiTheme.Violet)
        });
        stack.Children.Add(new TextBlock
        {
            Text = "Настройте карточку профиля — изменения появятся в чате после сохранения.",
            FontFamily = UiTheme.Font,
            FontSize = 11,
            Foreground = UiTheme.S(UiTheme.Muted),
            Margin = new Thickness(0, 4, 0, 0)
        });

        return new Border
        {
            Padding = new Thickness(24, 16),
            Background = UiTheme.S(UiTheme.Rail),
            BorderBrush = UiTheme.S(UiTheme.Stroke),
            BorderThickness = new Thickness(0, 0, 0, 1),
            Child = stack
        };
    }

    private Control BuildFooter()
    {
        var hint = new TextBlock
        {
            Text = "Пустое имя — в чате покажем @username.",
            FontFamily = UiTheme.Font,
            FontSize = 10.5,
            Foreground = UiTheme.S(UiTheme.Muted),
            VerticalAlignment = VerticalAlignment.Center
        };

        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center
        };

        var cancel = GhostButton("Отмена");
        cancel.Click += (_, _) => Close();
        buttons.Children.Add(cancel);

        var reset = GhostButton("Сбросить");
        reset.Margin = new Thickness(10, 0, 0, 0);
        reset.Click += (_, _) => ResetToInitial();
        buttons.Children.Add(reset);

        var save = PrimaryButton("Сохранить профиль");
        save.Margin = new Thickness(10, 0, 0, 0);
        save.Click += (_, _) => SaveProfile();
        buttons.Children.Add(save);

        var row = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        row.Children.Add(hint);
        Grid.SetColumn(buttons, 1);
        row.Children.Add(buttons);

        return new Border
        {
            Padding = new Thickness(24, 14),
            Background = UiTheme.S(UiTheme.Rail),
            BorderBrush = UiTheme.S(UiTheme.Stroke),
            BorderThickness = new Thickness(0, 1, 0, 0),
            Child = row
        };
    }

    // ------------------------------------------------------------------ Предпросмотр карточки

    private Control BuildPreviewCard()
    {
        var card = new Border
        {
            Background = UiTheme.Glass(),
            BorderBrush = UiTheme.S(UiTheme.Stroke),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(22),
            BoxShadow = UiTheme.CardShadow(),
            ClipToBounds = true,
            VerticalAlignment = VerticalAlignment.Top,
            Child = _previewStack
        };
        return card;
    }

    /// <summary>Полностью пересобирает карточку из текущего черновика.</summary>
    private void RefreshPreview()
    {
        _previewStack.Children.Clear();

        // Баннер перекрашивается вместе с выбранными цветами темы.
        _previewStack.Children.Add(new Border
        {
            Height = 104,
            Background = UiTheme.ProfileBanner(_draft)
        });

        var content = new StackPanel { Margin = new Thickness(18, 0, 18, 18) };

        var avatar = UiTheme.Avatar(_draft, 88);
        avatar.HorizontalAlignment = HorizontalAlignment.Left;
        avatar.VerticalAlignment = VerticalAlignment.Top;
        avatar.Margin = new Thickness(0, -44, 0, 10);
        avatar.BorderBrush = UiTheme.S(UiTheme.Panel);
        avatar.BorderThickness = new Thickness(4);
        content.Children.Add(avatar);

        content.Children.Add(new TextBlock
        {
            Text = _draft.EffectiveName,
            FontFamily = UiTheme.Font,
            FontSize = 20,
            FontWeight = FontWeight.Bold,
            Foreground = UiTheme.S(UiTheme.Text),
            TextTrimming = TextTrimming.CharacterEllipsis
        });

        content.Children.Add(new TextBlock
        {
            Text = _draft.Handle,
            FontFamily = UiTheme.Font,
            FontSize = 11.5,
            Foreground = UiTheme.S(UiTheme.Muted),
            TextTrimming = TextTrimming.CharacterEllipsis,
            Margin = new Thickness(0, 2, 0, 0)
        });

        content.Children.Add(BuildRoleBadge());
        content.Children.Add(BuildStatusPill());

        content.Children.Add(new Border
        {
            Height = 1,
            Background = UiTheme.S(UiTheme.Stroke),
            Margin = new Thickness(0, 15, 0, 12)
        });

        content.Children.Add(new TextBlock
        {
            Text = "О СЕБЕ",
            FontFamily = UiTheme.MonoFont,
            FontSize = 9.5,
            FontWeight = FontWeight.SemiBold,
            Foreground = UiTheme.S(UiTheme.Muted)
        });

        content.Children.Add(new TextBlock
        {
            Text = _draft.BioText,
            FontFamily = UiTheme.Font,
            FontSize = 11.5,
            Foreground = UiTheme.S(UiTheme.Muted),
            TextWrapping = TextWrapping.Wrap,
            MaxHeight = 116,
            ClipToBounds = true,
            Margin = new Thickness(0, 6, 0, 0)
        });

        _previewStack.Children.Add(content);
    }

    private Control BuildRoleBadge()
    {
        bool admin = _draft.IsAdmin;
        string role = string.IsNullOrWhiteSpace(_draft.Role) ? "User" : _draft.Role.Trim().ToUpperInvariant();

        return new Border
        {
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(0, 9, 0, 0),
            Padding = new Thickness(9, 3),
            CornerRadius = new CornerRadius(999),
            Background = admin ? UiTheme.S(UiTheme.Yellow, 64) : UiTheme.S(UiTheme.Violet, 64),
            BorderBrush = admin ? UiTheme.S(UiTheme.Yellow, 120) : UiTheme.S(UiTheme.Violet, 120),
            BorderThickness = new Thickness(1),
            Child = new TextBlock
            {
                Text = role,
                FontFamily = UiTheme.MonoFont,
                FontSize = 9,
                FontWeight = FontWeight.Bold,
                Foreground = admin ? UiTheme.S(UiTheme.Yellow) : UiTheme.S(UiTheme.Cyan)
            }
        };
    }

    private Control BuildStatusPill()
    {
        var body = new StackPanel { Orientation = Orientation.Horizontal };

        body.Children.Add(new Border
        {
            Width = 7,
            Height = 7,
            CornerRadius = new CornerRadius(3.5),
            Background = UiTheme.S(_draft.IsOnline ? UiTheme.Cyan : UiTheme.Muted),
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 6, 0)
        });

        body.Children.Add(new TextBlock
        {
            Text = _draft.StatusText,
            FontFamily = UiTheme.Font,
            FontSize = 11,
            Foreground = UiTheme.S(UiTheme.Text),
            TextTrimming = TextTrimming.CharacterEllipsis,
            VerticalAlignment = VerticalAlignment.Center
        });

        return new Border
        {
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(0, 8, 0, 0),
            Padding = new Thickness(10, 5),
            CornerRadius = new CornerRadius(999),
            Background = UiTheme.S(UiTheme.Panel),
            BorderBrush = UiTheme.S(UiTheme.Stroke),
            BorderThickness = new Thickness(1),
            Child = body
        };
    }

    // ------------------------------------------------------------------ Редактор

    private Control BuildEditor()
    {
        var panel = new StackPanel { Margin = new Thickness(12, 18, 10, 24) };

        // Отображаемое имя: пустое значение допустимо, сервер подставит username.
        _nameBox = EditorBox(
            string.IsNullOrWhiteSpace(_draft.Username) ? "Ваше имя" : _draft.Username,
            32);
        _nameBox.Text = _draft.DisplayName ?? "";
        _nameBox.TextChanged += (_, _) =>
        {
            _draft.DisplayName = _nameBox.Text ?? "";
            RefreshPreview();
        };
        panel.Children.Add(Section("ОТОБРАЖАЕМОЕ ИМЯ", _nameBox));

        // Пользовательский статус.
        _statusBox = EditorBox("Например: 🎮 Играю", 64);
        _statusBox.Text = _draft.CustomStatus ?? "";
        _statusBox.TextChanged += (_, _) =>
        {
            _draft.CustomStatus = _statusBox.Text ?? "";
            RefreshPreview();
        };
        panel.Children.Add(Section("СТАТУС", _statusBox));

        // Быстрые статусы одним нажатием.
        var chips = new WrapPanel { Margin = new Thickness(0, 2, 0, 0) };
        foreach (string status in ProfilePalette.QuickStatuses)
        {
            chips.Children.Add(QuickChip(status));
        }
        panel.Children.Add(Section("БЫСТРЫЙ СТАТУС", chips));

        panel.Children.Add(BuildBioSection());
        panel.Children.Add(BuildAvatarSection());
        panel.Children.Add(BuildAccentSection());
        panel.Children.Add(BuildBannerSection());

        return panel;
    }

    private Control BuildBioSection()
    {
        var stack = new StackPanel { Margin = new Thickness(0, 0, 0, 16) };

        var head = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,Auto"),
            Margin = new Thickness(0, 0, 0, 7)
        };

        head.Children.Add(FieldLabel("О СЕБЕ"));

        _bioCounter = new TextBlock
        {
            Text = "0/190",
            FontFamily = UiTheme.MonoFont,
            FontSize = 9.5,
            Foreground = UiTheme.S(UiTheme.Muted),
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center
        };
        Grid.SetColumn(_bioCounter, 1);
        head.Children.Add(_bioCounter);

        stack.Children.Add(head);

        _bioBox = new TextBox
        {
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            Height = 92,
            MaxLength = 190,
            FontFamily = UiTheme.Font,
            FontSize = 13,
            Background = UiTheme.S(UiTheme.SurfaceLight),
            BorderBrush = UiTheme.S(UiTheme.Stroke),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(11),
            Padding = new Thickness(13, 10),
            Foreground = UiTheme.S(UiTheme.Text),
            CaretBrush = UiTheme.S(UiTheme.Violet),
            SelectionBrush = UiTheme.S(UiTheme.Violet, 90)
        };
        _bioBox.Text = _draft.Bio ?? "";
        _bioBox.TextChanged += (_, _) =>
        {
            _draft.Bio = _bioBox.Text ?? "";
            UpdateBioCounter();
            RefreshPreview();
        };

        stack.Children.Add(_bioBox);
        UpdateBioCounter();
        return stack;
    }

    private Control BuildAvatarSection()
    {
        var swatches = new WrapPanel { Margin = new Thickness(0, 2, 0, 0) };

        var initial = SwatchButton("Инициал", 74, 38);
        initial.FontSize = 10.5;
        initial.BorderThickness = new Thickness(2);
        initial.Click += (_, _) =>
        {
            _draft.AvatarEmoji = "";
            RefreshSwatchSelection();
            RefreshPreview();
        };
        _avatarSwatches.Add((initial, null));
        swatches.Children.Add(initial);

        foreach (string emoji in ProfilePalette.AvatarEmojis)
        {
            var button = SwatchButton(emoji, 38, 38);
            string value = emoji;
            button.Click += (_, _) =>
            {
                _draft.AvatarEmoji = value;
                RefreshSwatchSelection();
                RefreshPreview();
            };
            _avatarSwatches.Add((button, value));
            swatches.Children.Add(button);
        }

        return Section("АВАТАР", swatches);
    }

    private Control BuildAccentSection()
    {
        var swatches = ColorSwatchRow(ProfilePalette.AccentColors, _accentSwatches, hex =>
        {
            _draft.AccentColor = hex;
            RefreshSwatchSelection();
            RefreshPreview();
        });
        return Section("АКЦЕНТНЫЙ ЦВЕТ", swatches);
    }

    private Control BuildBannerSection()
    {
        var swatches = ColorSwatchRow(ProfilePalette.BannerColors, _bannerSwatches, hex =>
        {
            _draft.BannerColor = hex;
            RefreshSwatchSelection();
            RefreshPreview();
        });
        return Section("ЦВЕТ БАННЕРА", swatches);
    }

    private WrapPanel ColorSwatchRow(
        IReadOnlyList<string> colors,
        List<(Button Button, string Value)> registry,
        Action<string> onPick)
    {
        var row = new WrapPanel { Margin = new Thickness(0, 2, 0, 0) };
        foreach (string hex in colors)
        {
            var button = ColorSwatch(hex);
            string value = hex;
            button.Click += (_, _) => onPick(value);
            registry.Add((button, value));
            row.Children.Add(button);
        }
        return row;
    }

    // ------------------------------------------------------------------ Действия

    private void ResetToInitial()
    {
        _draft = _initial.Clone();

        _nameBox.Text = _draft.DisplayName ?? "";
        _statusBox.Text = _draft.CustomStatus ?? "";
        _bioBox.Text = _draft.Bio ?? "";

        UpdateBioCounter();
        RefreshSwatchSelection();
        RefreshPreview();
    }

    private void SaveProfile()
    {
        // Нормализуем значения: обрезаем пробелы и ограничиваем длину.
        var saved = _draft.Clone();
        saved.DisplayName = Clamp(_nameBox.Text, 32);
        saved.CustomStatus = Clamp(_statusBox.Text, 64);
        saved.Bio = Clamp(_bioBox.Text, 190);
        saved.AvatarEmoji = (_draft.AvatarEmoji ?? "").Trim();
        saved.AccentColor = string.IsNullOrWhiteSpace(_draft.AccentColor)
            ? ProfilePalette.AccentColors[0]
            : _draft.AccentColor.Trim();
        saved.BannerColor = string.IsNullOrWhiteSpace(_draft.BannerColor)
            ? ProfilePalette.BannerColors[0]
            : _draft.BannerColor.Trim();

        _onSave(saved);
        Close();
    }

    private static string Clamp(string? value, int maxLength)
    {
        string text = (value ?? "").Trim();
        return text.Length <= maxLength ? text : text[..maxLength];
    }

    private void UpdateBioCounter()
    {
        int length = (_bioBox.Text ?? "").Length;
        _bioCounter.Text = $"{length}/190";
        _bioCounter.Foreground = length >= 190
            ? UiTheme.S(UiTheme.Error)
            : UiTheme.S(UiTheme.Muted);
    }

    private void RefreshSwatchSelection()
    {
        string avatar = string.IsNullOrWhiteSpace(_draft.AvatarEmoji)
            ? ""
            : _draft.AvatarEmoji.Trim();

        foreach (var (button, value) in _avatarSwatches)
        {
            bool selected = string.Equals(value ?? "", avatar, StringComparison.Ordinal);
            button.Background = selected ? UiTheme.S(UiTheme.Violet, 96) : UiTheme.S(UiTheme.SurfaceLight);
            button.BorderBrush = selected ? UiTheme.S(UiTheme.Violet) : UiTheme.S(UiTheme.Stroke);
            button.BorderThickness = new Thickness(2);
        }

        string accent = _draft.AccentColor ?? "";
        foreach (var (button, value) in _accentSwatches)
        {
            bool selected = string.Equals(value, accent, StringComparison.OrdinalIgnoreCase);
            button.BorderBrush = selected ? UiTheme.S(Colors.White) : UiTheme.S(0, 0, 0, 0);
            button.BorderThickness = new Thickness(2);
        }

        string banner = _draft.BannerColor ?? "";
        foreach (var (button, value) in _bannerSwatches)
        {
            bool selected = string.Equals(value, banner, StringComparison.OrdinalIgnoreCase);
            button.BorderBrush = selected ? UiTheme.S(Colors.White) : UiTheme.S(0, 0, 0, 0);
            button.BorderThickness = new Thickness(2);
        }
    }

    // ------------------------------------------------------------------ Мелкие контролы

    private static TextBlock FieldLabel(string text) => new()
    {
        Text = text,
        FontFamily = UiTheme.Font,
        FontSize = 9.5,
        FontWeight = FontWeight.SemiBold,
        Foreground = UiTheme.S(UiTheme.Muted),
        Margin = new Thickness(0, 0, 0, 7)
    };

    private static StackPanel Section(string label, Control content)
    {
        var stack = new StackPanel { Margin = new Thickness(0, 0, 0, 16) };
        stack.Children.Add(FieldLabel(label));
        stack.Children.Add(content);
        return stack;
    }

    private static TextBox EditorBox(string watermark, int maxLength) => new()
    {
        Watermark = watermark,
        MaxLength = maxLength,
        Height = 46,
        FontFamily = UiTheme.Font,
        FontSize = 13.5,
        Background = UiTheme.S(UiTheme.SurfaceLight),
        BorderBrush = UiTheme.S(UiTheme.Stroke),
        BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(11),
        Padding = new Thickness(13, 0),
        Foreground = UiTheme.S(UiTheme.Text),
        CaretBrush = UiTheme.S(UiTheme.Violet),
        SelectionBrush = UiTheme.S(UiTheme.Violet, 90)
    };

    private Button QuickChip(string status)
    {
        var button = new Button
        {
            Content = status,
            Margin = new Thickness(0, 0, 7, 7),
            Padding = new Thickness(11, 6),
            FontFamily = UiTheme.Font,
            FontSize = 11,
            Foreground = UiTheme.S(UiTheme.Text),
            Background = UiTheme.S(UiTheme.SurfaceLight),
            BorderBrush = UiTheme.S(UiTheme.Stroke),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(999),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            Cursor = new Cursor(StandardCursorType.Hand)
        };

        button.PointerEntered += (_, _) => button.Background = UiTheme.S(UiTheme.Selection);
        button.PointerExited += (_, _) => button.Background = UiTheme.S(UiTheme.SurfaceLight);
        button.Click += (_, _) =>
        {
            _statusBox.Text = status;
            _statusBox.Focus();
        };
        return button;
    }

    private static Button SwatchButton(string text, double width, double height) => new()
    {
        Content = text,
        Width = width,
        Height = height,
        Margin = new Thickness(0, 0, 7, 7),
        Padding = new Thickness(0),
        FontFamily = UiTheme.Font,
        FontSize = 17,
        Foreground = UiTheme.S(UiTheme.Text),
        Background = UiTheme.S(UiTheme.SurfaceLight),
        BorderBrush = UiTheme.S(UiTheme.Stroke),
        BorderThickness = new Thickness(2),
        CornerRadius = new CornerRadius(12),
        HorizontalContentAlignment = HorizontalAlignment.Center,
        VerticalContentAlignment = VerticalAlignment.Center,
        Cursor = new Cursor(StandardCursorType.Hand)
    };

    private static Button ColorSwatch(string hex)
    {
        var button = new Button
        {
            Width = 44,
            Height = 26,
            Margin = new Thickness(0, 0, 8, 8),
            Padding = new Thickness(0),
            Content = "",
            Background = UiTheme.S(ProfilePalette.Parse(hex, UiTheme.Violet)),
            BorderBrush = UiTheme.S(0, 0, 0, 0),
            BorderThickness = new Thickness(2),
            CornerRadius = new CornerRadius(9),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            Cursor = new Cursor(StandardCursorType.Hand)
        };
        ToolTip.SetTip(button, hex);
        button.PointerEntered += (_, _) => button.Opacity = 0.85;
        button.PointerExited += (_, _) => button.Opacity = 1;
        return button;
    }

    private static Button GhostButton(string text)
    {
        var button = new Button
        {
            Content = text,
            Height = 40,
            Padding = new Thickness(17, 0),
            FontFamily = UiTheme.Font,
            FontSize = 12.5,
            FontWeight = FontWeight.SemiBold,
            Foreground = UiTheme.S(UiTheme.Text),
            Background = UiTheme.S(UiTheme.SurfaceLight),
            BorderBrush = UiTheme.S(UiTheme.Stroke),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(11),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            Cursor = new Cursor(StandardCursorType.Hand)
        };

        button.PointerEntered += (_, _) => button.Background = UiTheme.S(UiTheme.Selection);
        button.PointerExited += (_, _) => button.Background = UiTheme.S(UiTheme.SurfaceLight);
        return button;
    }

    private static Button PrimaryButton(string text)
    {
        var button = new Button
        {
            Content = text,
            Height = 40,
            Padding = new Thickness(22, 0),
            FontFamily = UiTheme.Font,
            FontSize = 12.5,
            FontWeight = FontWeight.SemiBold,
            Foreground = UiTheme.S(Colors.White),
            Background = UiTheme.Accent(),
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(11),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            Cursor = new Cursor(StandardCursorType.Hand)
        };

        button.PointerEntered += (_, _) => button.Opacity = 0.86;
        button.PointerExited += (_, _) => button.Opacity = 1;
        return button;
    }
}
