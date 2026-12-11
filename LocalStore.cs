using System.Text.Encodings.Web;
using System.Text.Json;

namespace _18._11._26_client_CrossPlatform;

public sealed class CachedAttachment
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public long Size { get; set; }
}

public sealed class CachedMessage
{
    public string Id { get; set; } = "";
    public string ChatId { get; set; } = "";
    public string Author { get; set; } = "";
    public string AuthorDisplayName { get; set; } = "";
    public string Text { get; set; } = "";
    public string CreatedAt { get; set; } = "";
    public List<CachedAttachment> Attachments { get; set; } = new();
}

public sealed class LocalCacheData
{
    public string Username { get; set; } = "";
    public string LastWorkspaceId { get; set; } = "";
    public string LastChatId { get; set; } = "";
    public Dictionary<string, List<CachedMessage>> Messages { get; set; } = new();
    public Dictionary<string, string> Boards { get; set; } = new();
}

public sealed class SessionInfo
{
    public string Username { get; set; } = "";
    public string Token { get; set; } = "";
    public string Host { get; set; } = "127.0.0.1";
    public int Port { get; set; } = 5000;
    public string SavedAt { get; set; } = "";
}

public static class PulsePaths
{
    public static string Root
    {
        get
        {
            string folder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "PulseChat");
            Directory.CreateDirectory(folder);
            return folder;
        }
    }

    public static string CacheFolder
    {
        get
        {
            string folder = Path.Combine(Root, "cache");
            Directory.CreateDirectory(folder);
            return folder;
        }
    }

    public static string AttachmentFolder
    {
        get
        {
            string folder = Path.Combine(Root, "attachments");
            Directory.CreateDirectory(folder);
            return folder;
        }
    }

    public static string SessionFile => Path.Combine(Root, "session.json");

    public static string AttachmentPath(string attachmentId, string fileName)
    {
        string safe = Path.GetFileName(fileName ?? "");
        foreach (char invalid in Path.GetInvalidFileNameChars()) safe = safe.Replace(invalid, '_');
        if (safe.Length == 0) safe = "file";
        return Path.Combine(AttachmentFolder, attachmentId + "_" + safe);
    }
}

public static class SessionStore
{
    public static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static SessionInfo? Load()
    {
        try
        {
            if (!File.Exists(PulsePaths.SessionFile)) return null;
            return JsonSerializer.Deserialize<SessionInfo>(File.ReadAllText(PulsePaths.SessionFile), Json);
        }
        catch
        {
            return null;
        }
    }

    public static void Save(SessionInfo session)
    {
        try
        {
            session.SavedAt = DateTime.UtcNow.ToString("O");
            File.WriteAllText(PulsePaths.SessionFile, JsonSerializer.Serialize(session, Json));
        }
        catch { }
    }

    public static void Clear()
    {
        try { if (File.Exists(PulsePaths.SessionFile)) File.Delete(PulsePaths.SessionFile); }
        catch { }
    }
}

/// <summary>Локальный кэш сообщений и досок, привязанный к аккаунту чата.</summary>
public sealed class LocalCacheStore
{
    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = false,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public LocalCacheData Data { get; private set; } = new();
    public string Username { get; }

    public LocalCacheStore(string username)
    {
        Username = username;
        Load();
    }

    private string FilePath
    {
        get
        {
            string safe = Username;
            foreach (char invalid in Path.GetInvalidFileNameChars()) safe = safe.Replace(invalid, '_');
            return Path.Combine(PulsePaths.CacheFolder, $"cache-{safe}.json");
        }
    }

    private void Load()
    {
        try
        {
            if (!File.Exists(FilePath)) return;
            var loaded = JsonSerializer.Deserialize<LocalCacheData>(File.ReadAllText(FilePath), Json);
            if (loaded is not null)
            {
                loaded.Messages ??= new Dictionary<string, List<CachedMessage>>();
                loaded.Boards ??= new Dictionary<string, string>();
                Data = loaded;
            }
        }
        catch
        {
            Data = new LocalCacheData { Username = Username };
        }
    }

    public void Save()
    {
        try
        {
            Data.Username = Username;
            File.WriteAllText(FilePath, JsonSerializer.Serialize(Data, Json));
        }
        catch { }
    }

    public List<CachedMessage> GetMessages(string chatId)
    {
        return Data.Messages.TryGetValue(chatId, out var messages)
            ? messages.ToList()
            : new List<CachedMessage>();
    }

    public void AppendMessage(CachedMessage message)
    {
        if (string.IsNullOrWhiteSpace(message.Id)) return;
        if (!Data.Messages.TryGetValue(message.ChatId, out var messages))
        {
            messages = new List<CachedMessage>();
            Data.Messages[message.ChatId] = messages;
        }
        if (messages.Any(existing => existing.Id == message.Id)) return;
        messages.Add(message);
        SortAndTrim(messages);
        Save();
    }

    public void MergeHistory(string chatId, IEnumerable<CachedMessage> history)
    {
        if (!Data.Messages.TryGetValue(chatId, out var messages))
        {
            messages = new List<CachedMessage>();
            Data.Messages[chatId] = messages;
        }

        foreach (var message in history)
        {
            if (messages.Any(existing => existing.Id == message.Id)) continue;
            messages.Add(message);
        }
        SortAndTrim(messages);
        Save();
    }

    public void SetBoard(string workspaceId, string json)
    {
        if (string.IsNullOrWhiteSpace(workspaceId) || string.IsNullOrWhiteSpace(json)) return;
        Data.Boards[workspaceId] = json;
        Save();
    }

    public string? GetBoard(string workspaceId) =>
        Data.Boards.TryGetValue(workspaceId, out string? json) ? json : null;

    private static void SortAndTrim(List<CachedMessage> messages)
    {
        messages.Sort((a, b) => string.CompareOrdinal(a.CreatedAt, b.CreatedAt));
        if (messages.Count > 500) messages.RemoveRange(0, messages.Count - 500);
    }
}
