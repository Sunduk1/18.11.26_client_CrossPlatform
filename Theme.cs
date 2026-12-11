using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;

namespace _18._11._26_client_CrossPlatform;

/// <summary>Доступные оформления интерфейса.</summary>
public enum AppTheme
{
    Dark,
    Light,
    Accent
}

/// <summary>Палитра и мелкие визуальные примитивы интерфейса.</summary>
internal static class UiTheme
{
    public static readonly FontFamily Font = new("Inter, Segoe UI, sans-serif");
    public static readonly FontFamily MonoFont = new("Cascadia Mono, Consolas, monospace");

    // Палитра «нефрит и уголь»: холодный petrol-фон, бирюзовый акцент и янтарные детали.
    // Имена Violet/Blue сохранены как исторические роли, чтобы не трогать сотни вызовов.
    public static Color Violet { get; private set; } = Color.FromRgb(31, 139, 116);    // основной акцент
    public static Color Blue { get; private set; } = Color.FromRgb(22, 102, 85);       // наведение/глубина
    public static Color Cyan { get; private set; } = Color.FromRgb(87, 201, 164);      // успех и присутствие
    public static Color Yellow { get; private set; } = Color.FromRgb(239, 193, 94);
    public static Color Orange { get; private set; } = Color.FromRgb(233, 160, 74);
    public static Color Info { get; private set; } = Color.FromRgb(127, 188, 232);
    public static Color Text { get; private set; } = Color.FromRgb(236, 245, 242);
    public static Color Muted { get; private set; } = Color.FromRgb(178, 199, 194);
    public static Color Faint { get; private set; } = Color.FromRgb(138, 162, 157);
    public static Color Error { get; private set; } = Color.FromRgb(229, 96, 92);

    // Поверхности: от почти чёрного рельса до мягких приподнятых панелей.
    public static Color Surface { get; private set; } = Color.FromRgb(15, 25, 27);
    public static Color Rail { get; private set; } = Color.FromRgb(11, 19, 21);
    public static Color Panel { get; private set; } = Color.FromRgb(20, 34, 38);
    public static Color Main { get; private set; } = Color.FromRgb(24, 42, 46);
    public static Color SurfaceLight { get; private set; } = Color.FromRgb(34, 56, 60);
    public static Color Stroke { get; private set; } = Color.FromRgb(44, 70, 75);
    public static Color Selection { get; private set; } = Color.FromRgb(30, 71, 75);
    public static Color DangerSurface { get; private set; } = Color.FromRgb(42, 26, 27);

    public static AppTheme Current { get; private set; } = AppTheme.Dark;

    /// <summary>Вариант Fluent-темы для стандартных контролов (TextBox, ComboBox и т.д.).</summary>
    public static ThemeVariant Variant =>
        Current == AppTheme.Light ? ThemeVariant.Light : ThemeVariant.Dark;

    public static string Label(AppTheme theme) => theme switch
    {
        AppTheme.Light => "Белая",
        AppTheme.Accent => "Основной цвет",
        _ => "Чёрная"
    };

    public static AppTheme Parse(string? value) => (value ?? "").Trim().ToLowerInvariant() switch
    {
        "light" or "white" or "белая" or "светлая" => AppTheme.Light,
        "accent" or "primary" or "основной" or "бирюза" => AppTheme.Accent,
        _ => AppTheme.Dark
    };

    /// <summary>
    /// Переключает палитру. Уже созданные элементы сохраняют прежние кисти,
    /// поэтому окно после смены темы пересобирает содержимое.
    /// </summary>
    public static void Apply(AppTheme theme)
    {
        Current = theme;
        switch (theme)
        {
            case AppTheme.Light:
                ApplyLight();
                break;
            case AppTheme.Accent:
                ApplyAccent();
                break;
            default:
                ApplyDark();
                break;
        }
        SyncPlaceholders();
    }

    /// <summary>
    /// Подсказки (watermark) в TextBox рисуются по ресурсам Fluent-темы.
    /// Задаём их вручную, чтобы на светлой палитре текст не выцветал.
    /// </summary>
    public static void SyncPlaceholders()
    {
        if (Application.Current is not { } app) return;
        // PART_Watermark наследует Foreground TextBox и дополнительно умножается
        // на TextControlPlaceholderOpacity. Поэтому задаём тёмный/светлый текст
        // палитры и поднимаем прозрачность, чтобы подсказка не выцветала.
        app.Resources["TextControlPlaceholderForeground"] = S(Text);
        app.Resources["TextControlPlaceholderForegroundPointerOver"] = S(Text);
        app.Resources["TextControlPlaceholderForegroundFocused"] = S(Text);
        app.Resources["TextControlPlaceholderOpacity"] = 0.72;
    }

    private static void ApplyDark()
    {
        Violet = Color.FromRgb(31, 139, 116);
        Blue = Color.FromRgb(22, 102, 85);
        Cyan = Color.FromRgb(87, 201, 164);
        Yellow = Color.FromRgb(239, 193, 94);
        Orange = Color.FromRgb(233, 160, 74);
        Info = Color.FromRgb(127, 188, 232);
        Text = Color.FromRgb(236, 245, 242);
        Muted = Color.FromRgb(178, 199, 194);
        Faint = Color.FromRgb(138, 162, 157);
        Error = Color.FromRgb(229, 96, 92);
        Surface = Color.FromRgb(15, 25, 27);
        Rail = Color.FromRgb(11, 19, 21);
        Panel = Color.FromRgb(20, 34, 38);
        Main = Color.FromRgb(24, 42, 46);
        SurfaceLight = Color.FromRgb(34, 56, 60);
        Stroke = Color.FromRgb(44, 70, 75);
        Selection = Color.FromRgb(30, 71, 75);
        DangerSurface = Color.FromRgb(42, 26, 27);
    }

    private static void ApplyLight()
    {
        Violet = Color.FromRgb(20, 122, 100);
        Blue = Color.FromRgb(14, 86, 71);
        Cyan = Color.FromRgb(28, 145, 112);
        Yellow = Color.FromRgb(176, 128, 30);
        Orange = Color.FromRgb(190, 112, 34);
        Info = Color.FromRgb(42, 105, 160);
        Text = Color.FromRgb(20, 34, 30);
        Muted = Color.FromRgb(62, 87, 80);
        Faint = Color.FromRgb(95, 119, 112);
        Error = Color.FromRgb(190, 63, 59);
        Surface = Color.FromRgb(240, 246, 243);
        Rail = Color.FromRgb(228, 238, 233);
        Panel = Color.FromRgb(252, 255, 253);
        Main = Color.FromRgb(245, 250, 247);
        SurfaceLight = Color.FromRgb(226, 238, 232);
        Stroke = Color.FromRgb(205, 221, 214);
        Selection = Color.FromRgb(212, 235, 225);
        DangerSurface = Color.FromRgb(250, 234, 233);
    }

    private static void ApplyAccent()
    {
        // «Основной цвет»: глубокая бирюза как фон, янтарь остаётся акцентом.
        Violet = Color.FromRgb(45, 190, 153);
        Blue = Color.FromRgb(24, 128, 105);
        Cyan = Color.FromRgb(126, 230, 197);
        Yellow = Color.FromRgb(245, 201, 105);
        Orange = Color.FromRgb(238, 166, 84);
        Info = Color.FromRgb(140, 205, 240);
        Text = Color.FromRgb(234, 252, 245);
        Muted = Color.FromRgb(172, 214, 203);
        Faint = Color.FromRgb(132, 180, 168);
        Error = Color.FromRgb(240, 120, 116);
        Surface = Color.FromRgb(9, 38, 33);
        Rail = Color.FromRgb(7, 30, 26);
        Panel = Color.FromRgb(13, 55, 48);
        Main = Color.FromRgb(16, 66, 58);
        SurfaceLight = Color.FromRgb(28, 92, 81);
        Stroke = Color.FromRgb(58, 134, 118);
        Selection = Color.FromRgb(42, 118, 102);
        DangerSurface = Color.FromRgb(56, 28, 29);
    }

    public static SolidColorBrush S(Color color) => new(color);

    public static SolidColorBrush S(Color color, byte alpha) =>
        new(Color.FromArgb(alpha, color.R, color.G, color.B));

    public static SolidColorBrush S(int a, int r, int g, int b) =>
        new(Color.FromArgb((byte)a, (byte)r, (byte)g, (byte)b));

    public static SolidColorBrush S(int r, int g, int b) =>
        new(Color.FromRgb((byte)r, (byte)g, (byte)b));

    public static LinearGradientBrush Accent() => Gradient(Violet, Blue);

    /// <summary>Градиент бренда: бирюза уходит в глубокий petrol, а не в фиолетовый Discord.</summary>
    public static LinearGradientBrush Brand() => Gradient(Violet, Blue, Color.FromRgb(9, 20, 18));

    public static LinearGradientBrush Gradient(Color first, Color second, Color? third = null, bool diagonal = true)
    {
        var stops = new GradientStops { new GradientStop(first, 0), new GradientStop(second, third is null ? 1 : 0.58) };
        if (third is not null) stops.Add(new GradientStop(third.Value, 1));
        return new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = diagonal
                ? new RelativePoint(1, 1, RelativeUnit.Relative)
                : new RelativePoint(0, 1, RelativeUnit.Relative),
            GradientStops = stops
        };
    }

    public static LinearGradientBrush WindowBackground() => new()
    {
        StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
        EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
        GradientStops = new GradientStops
        {
            new GradientStop(Panel, 0),
            new GradientStop(Rail, 1)
        }
    };

    public static LinearGradientBrush Glass() => new()
    {
        StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
        EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
        GradientStops = new GradientStops
        {
            new GradientStop(SurfaceLight, 0),
            new GradientStop(Panel, 1)
        }
    };

    /// <summary>Полупрозрачная бирюзовая подсветка строки под курсором.</summary>
    public static SolidColorBrush Hover() => new(Color.FromArgb(34, Violet.R, Violet.G, Violet.B));

    public static BoxShadows CardShadow(byte alpha = 90, double blur = 24) => new(new BoxShadow
    {
        OffsetX = 0,
        OffsetY = 12,
        Blur = blur,
        Color = Color.FromArgb(alpha, 0, 0, 0)
    });

    public static BoxShadows GlowShadow(Color color, byte alpha = 90, double blur = 60) => new(new BoxShadow
    {
        OffsetX = 0,
        OffsetY = 0,
        Blur = blur,
        Spread = -18,
        Color = Color.FromArgb(alpha, color.R, color.G, color.B)
    });

    private static readonly (Color A, Color B)[] AvatarPalettes =
    {
        (Color.FromRgb(31, 139, 116), Color.FromRgb(20, 96, 80)),
        (Color.FromRgb(233, 160, 74), Color.FromRgb(196, 116, 48)),
        (Color.FromRgb(214, 108, 138), Color.FromRgb(166, 66, 96)),
        (Color.FromRgb(78, 138, 170), Color.FromRgb(44, 94, 122)),
        (Color.FromRgb(154, 154, 77), Color.FromRgb(107, 114, 52)),
        (Color.FromRgb(155, 107, 181), Color.FromRgb(105, 69, 133))
    };

    public static Border Avatar(string name, double size = 34)
    {
        int index = Math.Abs(name.GetHashCode() % AvatarPalettes.Length);
        var palette = AvatarPalettes[index];
        string initial = string.IsNullOrWhiteSpace(name) ? "?" : char.ToUpperInvariant(name[0]).ToString();

        return new Border
        {
            Width = size,
            Height = size,
            CornerRadius = new CornerRadius(size / 2),
            Background = Gradient(palette.A, palette.B),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Child = new TextBlock
            {
                Text = initial,
                FontFamily = Font,
                FontSize = size * 0.44,
                FontWeight = FontWeight.SemiBold,
                Foreground = S(Colors.White),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }
        };
    }

    /// <summary>Аватар из конструктора профиля: эмодзи или инициал на цветном градиенте.</summary>
    public static Border Avatar(UserProfile profile, double size = 34)
    {
        Color accent = ProfilePalette.Parse(profile.AccentColor, Violet);
        Color banner = ProfilePalette.Parse(profile.BannerColor, Blue);
        string glyph = string.IsNullOrWhiteSpace(profile.AvatarEmoji) ? profile.Initial : profile.AvatarEmoji.Trim();

        return new Border
        {
            Width = size,
            Height = size,
            CornerRadius = new CornerRadius(size / 2),
            Background = Gradient(accent, banner),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Child = new TextBlock
            {
                Text = glyph,
                FontFamily = Font,
                FontSize = size * (string.IsNullOrWhiteSpace(profile.AvatarEmoji) ? 0.44 : 0.5),
                FontWeight = FontWeight.SemiBold,
                Foreground = S(Colors.White),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }
        };
    }

    /// <summary>Градиент баннера профиля: акцентный цвет плавно переходит в цвет баннера.</summary>
    public static LinearGradientBrush ProfileBanner(UserProfile profile) =>
        Gradient(
            ProfilePalette.Parse(profile.AccentColor, Violet),
            ProfilePalette.Parse(profile.BannerColor, Blue),
            Surface);
}
