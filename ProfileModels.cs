using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Avalonia.Media;

namespace _18._11._26_client_CrossPlatform;

/// <summary>
/// Профиль пользователя: отображаемое имя, статус, «о себе»,
/// эмодзи-аватар и цветовая тема карточки.
/// </summary>
public sealed class UserProfile
{
    public string Username { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string Bio { get; set; } = "";
    public string CustomStatus { get; set; } = "";
    public string AvatarEmoji { get; set; } = "";
    public string AccentColor { get; set; } = ProfilePalette.AccentColors[0];
    public string BannerColor { get; set; } = ProfilePalette.BannerColors[0];
    public string Role { get; set; } = "User";
    public bool IsOnline { get; set; }
    public bool IsSelf { get; set; }

    [JsonIgnore]
    public string EffectiveName => string.IsNullOrWhiteSpace(DisplayName) ? Username : DisplayName.Trim();

    [JsonIgnore]
    public string Handle => "@" + Username;

    [JsonIgnore]
    public string Initial => string.IsNullOrWhiteSpace(EffectiveName)
        ? "?"
        : char.ToUpperInvariant(EffectiveName[0]).ToString();

    [JsonIgnore]
    public string StatusText => string.IsNullOrWhiteSpace(CustomStatus) ? "В сети" : CustomStatus;

    [JsonIgnore]
    public string BioText => string.IsNullOrWhiteSpace(Bio) ? "Пока без описания." : Bio;

    [JsonIgnore]
    public bool IsAdmin => string.Equals(Role, "Admin", StringComparison.OrdinalIgnoreCase);

    public UserProfile Clone() => (UserProfile)MemberwiseClone();
}

/// <summary>Пресеты конструктора профиля: цвета, эмодзи-аватары и парсинг HEX.</summary>
public static class ProfilePalette
{
    public static readonly string[] AccentColors =
    {
        "#1F8B74", "#E9A04A", "#D66C8A", "#4E8AAA",
        "#9A9A4D", "#9B6BB5", "#57C9A4", "#E5605C"
    };

    public static readonly string[] BannerColors =
    {
        "#166655", "#C47430", "#A64260", "#2C5E7A",
        "#6F7234", "#694585", "#1F8B74", "#2A1A1B"
    };

    public static readonly string[] AvatarEmojis =
    {
        "😀", "😎", "🚀", "🔥", "🎮", "🎧",
        "🐱", "🐼", "🦊", "🌙", "⚡", "💎",
        "🌸", "🍕", "☕", "🛠"
    };

    public static readonly string[] QuickStatuses =
    {
        "В сети", "🎮 Играю", "💻 Работаю", "🎧 Слушаю музыку",
        "☕ На перерыве", "🌙 Отошёл", "🚀 В потоке", "📚 Учусь"
    };

    public static Color Parse(string? hex, Color fallback)
    {
        if (string.IsNullOrWhiteSpace(hex)) return fallback;
        try
        {
            if (Color.TryParse(hex.Trim(), out var color)) return color;
        }
        catch
        {
            // Некорректный HEX просто заменяем цветом по умолчанию.
        }
        return fallback;
    }
}

/// <summary>Сериализация профиля для построчного протокола (<c>!profile|{json}</c>).</summary>
public static class ProfileProtocol
{
    public const string Prefix = "!profile|";

    public static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        // Не экранируем кириллицу и эмодзи: протокол остаётся читаемым в логах.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static string ToPayload(UserProfile profile) => JsonSerializer.Serialize(profile, Json);

    public static string Serialize(UserProfile profile) => Prefix + ToPayload(profile);

    public static UserProfile? Parse(string line)
    {
        if (string.IsNullOrWhiteSpace(line)) return null;
        string json = line.StartsWith(Prefix, StringComparison.Ordinal)
            ? line.Substring(Prefix.Length)
            : line;
        try
        {
            return JsonSerializer.Deserialize<UserProfile>(json, Json);
        }
        catch
        {
            return null;
        }
    }
}
