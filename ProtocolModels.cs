using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace _18._11._26_client_CrossPlatform;

public sealed class ClientRequest
{
    public string T { get; set; } = "";
    public string? Username { get; set; }
    public string? Password { get; set; }
    public string? Token { get; set; }
    public string? WorkspaceId { get; set; }
    public string? ChatId { get; set; }
    public string? ConversationId { get; set; }
    public string? AttachmentId { get; set; }
    public string? Name { get; set; }
    public string? Description { get; set; }
    public string? DisplayName { get; set; }
    public string? Bio { get; set; }
    public string? CustomStatus { get; set; }
    public string? AvatarEmoji { get; set; }
    public string? AccentColor { get; set; }
    public string? BannerColor { get; set; }
    public string? Status { get; set; }
    public string? Text { get; set; }
    public string? Notice { get; set; }
    public JsonElement? Board { get; set; }
    public List<OutgoingAttachment>? Attachments { get; set; }
}

public sealed class OutgoingAttachment
{
    public string Name { get; set; } = "";
    public string? Base64 { get; set; }
}

public sealed class WorkspaceDto
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string Owner { get; set; } = "";
    public string Role { get; set; } = "Member";
    public int MemberCount { get; set; }
    public string CreatedAt { get; set; } = "";
}

public sealed class ChatDto
{
    public string Id { get; set; } = "";
    public string WorkspaceId { get; set; } = "";
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string Kind { get; set; } = "text";
    public string CreatedAt { get; set; } = "";
}

public sealed class UserDto
{
    public string Username { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string Bio { get; set; } = "";
    public string CustomStatus { get; set; } = "";
    public string AvatarEmoji { get; set; } = "";
    public string AccentColor { get; set; } = "";
    public string BannerColor { get; set; } = "";
    public string Role { get; set; } = "User";
    public bool IsOnline { get; set; }
    public string Presence { get; set; } = "online";

    public string EffectiveName => string.IsNullOrWhiteSpace(DisplayName) ? Username : DisplayName.Trim();
}

public sealed class MemberDto
{
    public string Username { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string Role { get; set; } = "Member";
    public bool IsOnline { get; set; }
    public string Presence { get; set; } = "online";
    public string EffectiveName => string.IsNullOrWhiteSpace(DisplayName) ? Username : DisplayName.Trim();
}

public sealed class AttachmentDto
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public long Size { get; set; }
    public string? Base64 { get; set; }
}

public sealed class MessageDto
{
    public string Id { get; set; } = "";
    public string ChatId { get; set; } = "";
    public string Author { get; set; } = "";
    public string AuthorDisplayName { get; set; } = "";
    public string Text { get; set; } = "";
    public string CreatedAt { get; set; } = "";
    public List<AttachmentDto> Attachments { get; set; } = new();
}

/// <summary>Карточка личного диалога, отдельного от пространств и каналов.</summary>
public sealed class DmConversationDto
{
    public string Id { get; set; } = "";
    public string PeerUsername { get; set; } = "";
    public string PeerDisplayName { get; set; } = "";
    public string PeerRole { get; set; } = "User";
    public bool PeerIsOnline { get; set; }
    public string PeerPresence { get; set; } = "offline";
    public string LastText { get; set; } = "";
    public string LastAuthor { get; set; } = "";
    public string? LastMessageAt { get; set; }
    public int Unread { get; set; }
    public string CreatedAt { get; set; } = "";
}

public sealed class ServerEvent
{
    public string T { get; set; } = "";
    public string? Text { get; set; }
    public string? Token { get; set; }
    public UserDto? User { get; set; }
    public List<WorkspaceDto>? Workspaces { get; set; }
    public WorkspaceDto? Workspace { get; set; }
    public List<ChatDto>? Chats { get; set; }
    public List<MemberDto>? Members { get; set; }
    public JsonElement? Board { get; set; }
    public long? BoardVersion { get; set; }
    public string? UpdatedBy { get; set; }
    public List<MessageDto>? Messages { get; set; }
    public string? ChatId { get; set; }
    public MessageDto? Message { get; set; }
    public List<DmConversationDto>? Conversations { get; set; }
    public DmConversationDto? Conversation { get; set; }
    public string? ConversationId { get; set; }
    public List<UserDto>? Users { get; set; }
    public string? Username { get; set; }
    public string? Status { get; set; }
    public string? WorkspaceId { get; set; }
    public long? Version { get; set; }
    public AttachmentDto? Attachment { get; set; }
}

public static class Protocol
{
    public static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static string Serialize(object value) => JsonSerializer.Serialize(value, Options);

    public static ServerEvent? ParseEvent(string line)
    {
        try
        {
            return JsonSerializer.Deserialize<ServerEvent>(line, Options);
        }
        catch
        {
            return null;
        }
    }
}
