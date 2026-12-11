using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Avalonia.Threading;

namespace _18._11._26_client_CrossPlatform;

public enum MessageKind { Chat, System, Hint, Error }

public sealed class AttachmentInfo
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public long Size { get; init; }
    public string SizeLabel => Size >= 1024 * 1024
        ? $"{Size / 1024.0 / 1024.0:0.#} МБ"
        : Size >= 1024 ? $"{Size / 1024.0:0.#} КБ" : $"{Size} Б";
    public string LocalPath => string.IsNullOrWhiteSpace(Id) ? "" : PulsePaths.AttachmentPath(Id, Name);
}

public sealed class ChatMessage
{
    public string Id { get; init; } = "";
    public string ChatId { get; init; } = "";
    public string Author { get; init; } = "";
    public string AuthorUsername { get; init; } = "";
    public string Text { get; init; } = "";
    public bool IsOwn { get; init; }
    public MessageKind Kind { get; init; }
    public DateTime Time { get; init; } = DateTime.Now;
    public List<AttachmentInfo> Attachments { get; init; } = new();
    public string DisplayTime => Time.ToString("HH:mm");
    public string Initials => string.IsNullOrWhiteSpace(Author) ? "?" : char.ToUpperInvariant(Author[0]).ToString();
    public bool HasText => !string.IsNullOrWhiteSpace(Text);
}

/// <summary>Локальное присутствие участника.</summary>
public enum UserPresence { Online, DoNotDisturb, Offline }

public sealed class OnlineUser
{
    public string Username { get; init; } = "";
    public string Name { get; init; } = "";
    public string Role { get; init; } = "User";
    public string Channel { get; init; } = "";
    public bool IsSelf { get; init; }
    public UserPresence Presence { get; init; } = UserPresence.Online;
    public bool IsAdmin => string.Equals(Role, "Admin", StringComparison.OrdinalIgnoreCase);
    public bool IsOffline => Presence == UserPresence.Offline;
    public string RoleLabel => IsAdmin ? "Администратор" : "Участник";
    public string PresenceLabel => Presence switch
    {
        UserPresence.DoNotDisturb => "Не беспокоить",
        UserPresence.Offline => "Не в сети",
        _ => "В сети"
    };
}

public sealed class ChannelInfo
{
    public string Id { get; init; } = "";
    public string WorkspaceId { get; init; } = "";
    public string Name { get; init; } = "";
    public string Description { get; init; } = "";
    public string Kind { get; init; } = "text";
    public bool IsNotifications => Kind == "notifications";
}

public sealed class MemberInfo
{
    public string Username { get; init; } = "";
    public string Name { get; init; } = "";
    public string Role { get; init; } = "Member";
    public bool IsOnline { get; init; }
    public string Presence { get; init; } = "offline";
    public bool IsOwner => string.Equals(Role, "Owner", StringComparison.OrdinalIgnoreCase);
    public string RoleLabel => IsOwner ? "Владелец" : "Участник";
    public string PresenceLabel => Presence switch
    {
        "online" => "В сети",
        "dnd" => "Не беспокоить",
        "invisible" or "offline" => "Не в сети",
        _ => IsOnline ? "В сети" : "Не в сети"
    };
}

/// <summary>Личный диалог между двумя людьми. Живёт отдельно от пространств и каналов.</summary>
public sealed class DmConversation
{
    public string Id { get; init; } = "";
    public string PeerUsername { get; init; } = "";
    public string PeerName { get; init; } = "";
    public string PeerRole { get; init; } = "User";
    public bool PeerIsOnline { get; init; }
    public string PeerPresence { get; init; } = "offline";
    public string LastText { get; init; } = "";
    public string LastAuthor { get; init; } = "";
    public bool LastAuthorIsSelf { get; init; }
    public DateTime? LastMessageAt { get; init; }
    public DateTime CreatedAt { get; init; }
    public int Unread { get; init; }

    public bool HasUnread => Unread > 0;
    public string DisplayName => string.IsNullOrWhiteSpace(PeerName) ? PeerUsername : PeerName;
    public string PresenceLabel => PeerPresence switch
    {
        "online" => "В сети",
        "dnd" => "Не беспокоить",
        "invisible" or "offline" => "Не в сети",
        _ => PeerIsOnline ? "В сети" : "Не в сети"
    };
    public string Initials => string.IsNullOrWhiteSpace(DisplayName)
        ? "?"
        : char.ToUpperInvariant(DisplayName[0]).ToString();
    public string TimeLabel => LastMessageAt is null
        ? ""
        : LastMessageAt.Value.Date == DateTime.Today
            ? LastMessageAt.Value.ToString("HH:mm")
            : LastMessageAt.Value.ToString("dd.MM");
    public string LastPreview
    {
        get
        {
            string text = (LastText ?? "").Replace("\r", " ").Replace("\n", " ").Trim();
            if (text.Length == 0) return "Личный диалог";
            if (text.Length > 56) text = text[..53] + "…";
            return LastAuthorIsSelf ? "Вы: " + text : text;
        }
    }
}

public sealed class WorkspaceInfo
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public string Description { get; init; } = "";
    public string Owner { get; init; } = "";
    public string Role { get; init; } = "Member";
    public int MemberCount { get; init; }
    public bool IsOwner => Role == "Owner";
    public string Initials
    {
        get
        {
            string[] parts = Name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 2) return (parts[0][0].ToString() + parts[1][0]).ToUpperInvariant();
            return Name.Length >= 2 ? Name[..2].ToUpperInvariant() : Name.ToUpperInvariant();
        }
    }
}

public sealed class MainViewModel : INotifyPropertyChanged
{
    private readonly ChatClient _client = new();
    private readonly ClientConfig _config;
    private CancellationTokenSource? _authWatch;

    private string _host;
    private int _port;
    private string _login = "";
    private string _password = "";
    private string _status = "Не подключено";
    private string _error = "";
    private string _currentUser = "";
    private string _currentRole = "";
    private string _currentChannel = "";
    private string _currentChatId = "";
    private WorkspaceInfo? _currentWorkspace;
    private bool _isAuthenticated;
    private bool _isBusy;
    private UserProfile? _ownProfile;
    private UserPresence _selfPresence = UserPresence.Online;
    private LocalCacheStore? _cache;
    private SessionInfo? _session;
    private string? _pendingOpenAttachmentId;
    private readonly HashSet<string> _attachmentRequests = new(StringComparer.OrdinalIgnoreCase);
    private string _currentDmId = "";
    private DmConversation? _currentDm;

    public ObservableCollection<ChatMessage> Messages { get; } = new();
    public ObservableCollection<OnlineUser> OnlineUsers { get; } = new();
    public ObservableCollection<OnlineUser> OfflineUsers { get; } = new();
    public ObservableCollection<ChannelInfo> Channels { get; } = new();
    public ObservableCollection<WorkspaceInfo> Workspaces { get; } = new();
    public ObservableCollection<MemberInfo> WorkspaceMembers { get; } = new();
    public ObservableCollection<DmConversation> DmConversations { get; } = new();
    public ObservableCollection<ChatMessage> DmMessages { get; } = new();

    public event PropertyChangedEventHandler? PropertyChanged;
    public event EventHandler? StateChanged;
    public event EventHandler? CommandHelpRequested;
    public event Action<UserProfile>? ProfileReceived;
    public event Action? WorkspacesChanged;
    public event Action? ChatsChanged;
    public event Action<string>? NotificationReceived;
    public event Action<string, JsonElement, long>? BoardStateReceived;
    public event Action? DmsChanged;

    public MainViewModel()
    {
        _config = ClientConfig.Load();
        _host = _config.Host;
        _port = _config.Port;

        _client.StatusChanged += s =>
        {
            if (Dispatcher.UIThread.CheckAccess()) StatusText = s;
            else Dispatcher.UIThread.Post(() => StatusText = s);
        };
        _client.LineReceived += HandleLine;
        _client.Disconnected += OnDisconnected;

        Messages.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(MessageCount));
            while (Messages.Count > 500) Messages.RemoveAt(0);
        };
        OnlineUsers.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(OnlineCount));
            OnPropertyChanged(nameof(OnlineLabel));
            StateChanged?.Invoke(this, EventArgs.Empty);
        };
        OfflineUsers.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(OfflineCount));
            OnPropertyChanged(nameof(OnlineLabel));
            StateChanged?.Invoke(this, EventArgs.Empty);
        };
        Workspaces.CollectionChanged += (_, _) => WorkspacesChanged?.Invoke();
        Channels.CollectionChanged += (_, _) => ChatsChanged?.Invoke();
    }

    public string Host { get => _host; set => Set(ref _host, value); }
    public int Port { get => _port; set => Set(ref _port, value); }
    public string Login { get => _login; set => Set(ref _login, value); }
    public string Password { get => _password; set => Set(ref _password, value); }
    public string StatusText { get => _status; private set => Set(ref _status, value); }
    public string ErrorText { get => _error; private set => Set(ref _error, value); }
    public string CurrentUser { get => _currentUser; private set => Set(ref _currentUser, value); }
    public string CurrentRole { get => _currentRole; private set => Set(ref _currentRole, value); }

    public WorkspaceInfo? CurrentWorkspace
    {
        get => _currentWorkspace;
        private set
        {
            _currentWorkspace = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(CurrentWorkspaceName));
        }
    }

    public string CurrentWorkspaceName => CurrentWorkspace?.Name ?? "Pulse Workspace";

    public UserProfile? OwnProfile
    {
        get => _ownProfile;
        private set
        {
            _ownProfile = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(CurrentDisplayName));
        }
    }

    public string CurrentDisplayName =>
        !string.IsNullOrWhiteSpace(_ownProfile?.DisplayName) ? _ownProfile!.DisplayName.Trim() : CurrentUser;

    public bool IsAuthenticated { get => _isAuthenticated; private set => Set(ref _isAuthenticated, value); }
    public bool IsBusy { get => _isBusy; private set => Set(ref _isBusy, value); }
    public int OnlineCount => OnlineUsers.Count;
    public int OfflineCount => OfflineUsers.Count;
    public string OnlineLabel => OfflineCount == 0
        ? (OnlineCount == 1 ? "1 участник" : $"{OnlineCount} участников")
        : $"{OnlineCount} в сети · {OfflineCount} не в сети";
    public int MessageCount => Messages.Count;
    public string Endpoint => $"{_host}:{_port}";

    public UserPresence SelfPresence
    {
        get => _selfPresence;
        set
        {
            if (_selfPresence == value) return;
            _selfPresence = value;
            OnPropertyChanged();
            RebuildSelfPresence();
            if (IsAuthenticated)
                _ = SendRequestAsync(new ClientRequest { T = "presence.set", Status = PresenceToWire(value) });
        }
    }

    public string CurrentChannel
    {
        get => _currentChannel;
        private set => Set(ref _currentChannel, value);
    }

    public string CurrentChatId => _currentChatId;
    public bool IsAdmin => string.Equals(CurrentRole, "Admin", StringComparison.OrdinalIgnoreCase);

    public DmConversation? CurrentDm
    {
        get => _currentDm;
        private set
        {
            _currentDm = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(HasCurrentDm));
        }
    }

    public string CurrentDmId => _currentDmId;
    public bool HasCurrentDm => !string.IsNullOrWhiteSpace(_currentDmId);

    public async Task<bool> TryRestoreSessionAsync()
    {
        var saved = SessionStore.Load();
        if (saved is null || string.IsNullOrWhiteSpace(saved.Token)) return false;

        Host = string.IsNullOrWhiteSpace(saved.Host) ? _host : saved.Host;
        if (saved.Port is > 0 and <= 65535) Port = saved.Port;

        StatusText = "Восстановление сессии…";
        IsBusy = true;
        bool connected = await _client.ConnectAsync(Host, Port);
        if (!connected)
        {
            IsBusy = false;
            StatusText = "Сервер недоступен";
            return false;
        }

        _session = saved;
        AppLog.Info("auth", $"Restoring session for {saved.Username}");
        await SendRequestAsync(new ClientRequest { T = "auth.token", Token = saved.Token });
        StartAuthWatch();
        return true;
    }

    public async Task SignInAsync(bool register)
    {
        if (IsBusy) return;

        Login = Login.Trim();
        ErrorText = "";
        if (string.IsNullOrWhiteSpace(Login) || string.IsNullOrWhiteSpace(Password))
        {
            ErrorText = "Введите логин и пароль.";
            return;
        }
        if (Login.Any(char.IsWhiteSpace) || Password.Any(char.IsWhiteSpace))
        {
            ErrorText = "Логин и пароль не должны содержать пробелы.";
            return;
        }
        if (Port is <= 0 or > 65535)
        {
            ErrorText = "Порт должен быть числом от 1 до 65535.";
            return;
        }

        IsBusy = true;
        StatusText = "Подключение…";

        if (!_client.IsConnected)
        {
            bool connected = await _client.ConnectAsync(_host, Port);
            if (!connected)
            {
                IsBusy = false;
                ErrorText = "Не удалось подключиться к серверу. Проверьте адрес и порт.";
                StatusText = "Нет соединения";
                return;
            }
        }

        _config.Host = _host;
        _config.Port = Port;
        _config.Save();

        await SendRequestAsync(new ClientRequest
        {
            T = register ? "auth.register" : "auth.login",
            Username = Login,
            Password = Password
        });

        Password = "";
        StatusText = "Проверка данных…";
        StartAuthWatch();
    }

    private void StartAuthWatch()
    {
        _authWatch?.Cancel();
        _authWatch = new CancellationTokenSource();
        _ = WatchAuthAsync(_authWatch.Token);
    }

    public async Task SendAsync(string text)
    {
        if (text.Trim().Equals("/help", StringComparison.OrdinalIgnoreCase))
            CommandHelpRequested?.Invoke(this, EventArgs.Empty);

        if (!IsAuthenticated || !_client.IsConnected)
        {
            AddHint("Нет соединения с сервером.", MessageKind.Error);
            return;
        }

        if (string.IsNullOrWhiteSpace(_currentChatId))
        {
            AddHint("Сначала выберите чат.", MessageKind.Hint);
            return;
        }

        await SendMessageAsync(text, null);
    }

    public async Task SendMessageAsync(string text, IReadOnlyList<string>? filePaths)
    {
        if (!IsAuthenticated || !_client.IsConnected)
        {
            AddHint("Нет соединения с сервером.", MessageKind.Error);
            return;
        }
        if (string.IsNullOrWhiteSpace(_currentChatId))
        {
            AddHint("Сначала выберите чат.", MessageKind.Hint);
            return;
        }

        var attachments = new List<OutgoingAttachment>();
        foreach (string path in (filePaths ?? Array.Empty<string>()).Take(5))
        {
            try
            {
                var info = new FileInfo(path);
                if (!info.Exists) continue;
                if (info.Length > 8 * 1024 * 1024)
                {
                    AddHint($"Файл «{info.Name}» больше 8 МБ и не был отправлен.", MessageKind.Error);
                    continue;
                }
                byte[] bytes = await File.ReadAllBytesAsync(path);
                attachments.Add(new OutgoingAttachment
                {
                    Name = info.Name,
                    Base64 = Convert.ToBase64String(bytes)
                });
            }
            catch (Exception ex)
            {
                AddHint($"Не удалось прочитать файл: {ex.Message}", MessageKind.Error);
            }
        }

        if (string.IsNullOrWhiteSpace(text) && attachments.Count == 0) return;

        await SendRequestAsync(new ClientRequest
        {
            T = "chat.send",
            ChatId = _currentChatId,
            Text = text,
            Attachments = attachments
        });
    }

    public void RequestUsers()
    {
        if (IsAuthenticated) _ = SendRequestAsync(new ClientRequest { T = "users.all" });
    }

    public void RequestDms()
    {
        if (IsAuthenticated) _ = SendRequestAsync(new ClientRequest { T = "dm.list" });
    }

    /// <summary>Открывает личный диалог с человеком — независимо от текущего пространства.</summary>
    public void OpenDmWith(string username)
    {
        if (!IsAuthenticated || string.IsNullOrWhiteSpace(username)) return;
        username = username.Trim().TrimStart('@');
        if (username.Equals(CurrentUser, StringComparison.OrdinalIgnoreCase)) return;

        var existing = DmConversations.FirstOrDefault(item =>
            item.PeerUsername.Equals(username, StringComparison.OrdinalIgnoreCase));
        if (existing is not null)
        {
            OpenDmById(existing.Id);
            return;
        }

        var user = OnlineUsers.Concat(OfflineUsers).FirstOrDefault(item =>
            item.Username.Equals(username, StringComparison.OrdinalIgnoreCase));
        _currentDmId = "";
        CurrentDm = new DmConversation
        {
            PeerUsername = username,
            PeerName = user?.Name ?? username,
            PeerRole = user?.Role ?? "User",
            PeerIsOnline = user is not null && !user.IsOffline,
            PeerPresence = user?.Presence switch
            {
                UserPresence.DoNotDisturb => "dnd",
                UserPresence.Offline => "offline",
                null => "offline",
                _ => "online"
            }
        };
        DmMessages.Clear();
        DmsChanged?.Invoke();
        _ = SendRequestAsync(new ClientRequest { T = "dm.open", Username = username });
    }

    public void OpenDmById(string conversationId)
    {
        if (!IsAuthenticated || string.IsNullOrWhiteSpace(conversationId)) return;
        var conversation = DmConversations.FirstOrDefault(item => item.Id == conversationId);
        _currentDmId = conversationId;
        if (conversation is not null) CurrentDm = conversation;
        DmMessages.Clear();
        DmsChanged?.Invoke();
        _ = SendRequestAsync(new ClientRequest { T = "dm.open", ConversationId = conversationId });
    }

    public void CloseDm()
    {
        _currentDmId = "";
        CurrentDm = null;
        DmMessages.Clear();
        DmsChanged?.Invoke();
    }

    public async Task SendDmAsync(string text, IReadOnlyList<string>? filePaths)
    {
        if (!IsAuthenticated || !_client.IsConnected)
        {
            AddHint("Нет соединения с сервером.", MessageKind.Error);
            return;
        }
        if (string.IsNullOrWhiteSpace(_currentDmId))
        {
            AddHint("Сначала выберите личный диалог.", MessageKind.Hint);
            return;
        }

        var attachments = new List<OutgoingAttachment>();
        foreach (string path in (filePaths ?? Array.Empty<string>()).Take(5))
        {
            try
            {
                var info = new FileInfo(path);
                if (!info.Exists) continue;
                if (info.Length > 8 * 1024 * 1024)
                {
                    AddHint($"Файл «{info.Name}» больше 8 МБ и не был отправлен.", MessageKind.Error);
                    continue;
                }
                byte[] bytes = await File.ReadAllBytesAsync(path);
                attachments.Add(new OutgoingAttachment
                {
                    Name = info.Name,
                    Base64 = Convert.ToBase64String(bytes)
                });
            }
            catch (Exception ex)
            {
                AddHint($"Не удалось прочитать файл: {ex.Message}", MessageKind.Error);
            }
        }

        if (string.IsNullOrWhiteSpace(text) && attachments.Count == 0) return;

        await SendRequestAsync(new ClientRequest
        {
            T = "dm.send",
            ConversationId = _currentDmId,
            Text = text,
            Attachments = attachments
        });
    }

    public void RequestChannels()
    {
        // Состав чатов приходит в workspace.state после любого изменения.
    }

    public void RequestProfile(string? username = null)
    {
        if (!IsAuthenticated) return;
        _ = SendRequestAsync(new ClientRequest { T = "profile.get", Username = username?.Trim().TrimStart('@') });
    }

    public void SaveProfile(UserProfile profile)
    {
        if (!IsAuthenticated)
        {
            AddHint("Нет соединения с сервером.", MessageKind.Error);
            return;
        }

        profile.Username = CurrentUser;
        profile.Role = CurrentRole;
        profile.IsSelf = true;
        profile.IsOnline = true;
        ApplySelfProfile(profile);

        _ = SendRequestAsync(new ClientRequest
        {
            T = "profile.update",
            DisplayName = profile.DisplayName,
            Bio = profile.Bio,
            CustomStatus = profile.CustomStatus,
            AvatarEmoji = profile.AvatarEmoji,
            AccentColor = profile.AccentColor,
            BannerColor = profile.BannerColor
        });
    }

    public UserProfile CreateFallbackProfile() => new()
    {
        Username = CurrentUser,
        Role = CurrentRole,
        IsSelf = true,
        IsOnline = IsAuthenticated
    };

    public void ChangePassword(string current, string next)
    {
        if (!IsAuthenticated) return;
        if (string.IsNullOrWhiteSpace(current) || string.IsNullOrWhiteSpace(next) || next.Length < 4)
        {
            AddHint("Пароль слишком короткий или не заполнен.", MessageKind.Error);
            return;
        }
        if (current.Any(char.IsWhiteSpace) || next.Any(char.IsWhiteSpace))
        {
            AddHint("Пароль не должен содержать пробелы.", MessageKind.Error);
            return;
        }

        _ = SendRequestAsync(new ClientRequest { T = "auth.password", Password = current, Name = next });
    }

    public Task CreateWorkspaceAsync(string name, string description) =>
        SendRequestAsync(new ClientRequest { T = "workspace.create", Name = name, Description = description });

    public Task UpdateWorkspaceAsync(string id, string name, string description) =>
        SendRequestAsync(new ClientRequest { T = "workspace.update", WorkspaceId = id, Name = name, Description = description });

    public Task DeleteWorkspaceAsync(string id) =>
        SendRequestAsync(new ClientRequest { T = "workspace.delete", WorkspaceId = id });

    public Task AddMemberAsync(string username, string? workspaceId = null) =>
        SendRequestAsync(new ClientRequest
        {
            T = "workspace.addMember",
            WorkspaceId = workspaceId ?? _currentWorkspace?.Id,
            Username = username
        });

    public Task RemoveMemberAsync(string username, string? workspaceId = null) =>
        SendRequestAsync(new ClientRequest
        {
            T = "workspace.removeMember",
            WorkspaceId = workspaceId ?? _currentWorkspace?.Id,
            Username = username
        });

    public Task CreateChannelAsync(string name, string description = "")
    {
        name = NormalizeCommandArgument(name);
        if (name.Length == 0) return Task.CompletedTask;
        return SendRequestAsync(new ClientRequest
        {
            T = "chat.create",
            WorkspaceId = _currentWorkspace?.Id,
            Name = name,
            Description = NormalizeCommandArgument(description)
        });
    }

    public Task UpdateChannelDescriptionAsync(string name, string description)
    {
        var chat = FindChannel(name);
        if (chat is null) return Task.CompletedTask;
        return SendRequestAsync(new ClientRequest
        {
            T = "chat.update",
            ChatId = chat.Id,
            Name = chat.Name,
            Description = NormalizeCommandArgument(description)
        });
    }

    public Task RenameChannelAsync(string oldName, string newName)
    {
        var chat = FindChannel(oldName);
        newName = NormalizeCommandArgument(newName);
        if (chat is null || newName.Length == 0) return Task.CompletedTask;
        return SendRequestAsync(new ClientRequest
        {
            T = "chat.update",
            ChatId = chat.Id,
            Name = newName,
            Description = chat.Description
        });
    }

    /// <summary>Сохраняет новое имя и описание чата одним запросом.</summary>
    public Task UpdateChannelAsync(string oldName, string newName, string description)
    {
        var chat = FindChannel(oldName);
        newName = NormalizeCommandArgument(newName);
        if (chat is null || newName.Length == 0) return Task.CompletedTask;
        return SendRequestAsync(new ClientRequest
        {
            T = "chat.update",
            ChatId = chat.Id,
            Name = newName,
            Description = NormalizeCommandArgument(description)
        });
    }

    public Task DeleteChannelAsync(string name)
    {
        var chat = FindChannel(name);
        return chat is null ? Task.CompletedTask : SendRequestAsync(new ClientRequest { T = "chat.delete", ChatId = chat.Id });
    }

    public void JoinChannel(string name)
    {
        var chat = FindChannel(name);
        if (chat is null) return;
        OpenChat(chat);
    }

    public void OpenChatById(string chatId)
    {
        var chat = Channels.FirstOrDefault(item => item.Id == chatId);
        if (chat is not null) OpenChat(chat);
    }

    public void SwitchWorkspace(string workspaceId)
    {
        if (string.IsNullOrWhiteSpace(workspaceId)) return;
        var workspace = Workspaces.FirstOrDefault(item => item.Id == workspaceId);
        if (workspace is null) return;

        CurrentWorkspace = workspace;
        _currentChannel = "";
        _currentChatId = "";
        OnPropertyChanged(nameof(CurrentChannel));
        OnPropertyChanged(nameof(CurrentChatId));
        Channels.Clear();
        Messages.Clear();
        WorkspaceMembers.Clear();
        if (_cache is not null)
        {
            _cache.Data.LastWorkspaceId = workspace.Id;
            _cache.Save();
        }

        _ = SendRequestAsync(new ClientRequest { T = "workspace.open", WorkspaceId = workspace.Id });
        WorkspacesChanged?.Invoke();
    }

    public void SaveBoard(TaskBoard board)
    {
        if (!IsAuthenticated || CurrentWorkspace is null) return;
        string json = board.ToJson();
        JsonElement element;
        try { element = JsonSerializer.Deserialize<JsonElement>(json, Protocol.Options); }
        catch { return; }

        _cache?.SetBoard(CurrentWorkspace.Id, json);
        string? notice = board.LastAction;
        board.LastAction = null;

        _ = SendRequestAsync(new ClientRequest
        {
            T = "board.save",
            WorkspaceId = CurrentWorkspace.Id,
            Board = element,
            Notice = notice
        });
    }

    public void OpenAttachment(AttachmentInfo attachment)
    {
        if (string.IsNullOrWhiteSpace(attachment.Id)) return;
        string path = attachment.LocalPath;
        if (File.Exists(path))
        {
            OpenFile(path);
            return;
        }

        _pendingOpenAttachmentId = attachment.Id;
        RequestAttachment(attachment);
    }

    public void RequestAttachment(AttachmentInfo attachment)
    {
        if (string.IsNullOrWhiteSpace(attachment.Id)) return;
        if (File.Exists(attachment.LocalPath)) return;
        if (!_attachmentRequests.Add(attachment.Id)) return;
        _ = SendRequestAsync(new ClientRequest { T = "file.get", AttachmentId = attachment.Id });
    }

    public async Task LogoutAsync()
    {
        if (_client.IsConnected && IsAuthenticated)
        {
            try
            {
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(2));
                var sendTask = SendRequestAsync(new ClientRequest { T = "auth.logout", Token = _session?.Token });
                await Task.WhenAny(sendTask, Task.Delay(Timeout.Infinite, cts.Token));
            }
            catch { }
        }

        SessionStore.Clear();
        _session = null;
        ResetSessionState("Не подключено", "");
        AppLog.Info("auth", "User logged out");
    }

    public void SaveEndpoint(string host, string portText)
    {
        Host = string.IsNullOrWhiteSpace(host) ? "127.0.0.1" : host.Trim();
        if (int.TryParse(portText.Trim(), out int p) && p is > 0 and <= 65535)
            Port = p;

        _config.Host = Host;
        _config.Port = Port;
        _config.Save();
        OnPropertyChanged(nameof(Endpoint));
        StatusText = $"Адрес сохранён · {Endpoint}";
    }

    /// <summary>Оформление, выбранное пользователем. Хранится в client_config.json.</summary>
    public AppTheme Theme => UiTheme.Parse(_config.Theme);

    public void SaveTheme(AppTheme theme)
    {
        _config.Theme = theme.ToString().ToLowerInvariant();
        _config.Save();
        OnPropertyChanged(nameof(Theme));
    }

    public void Disconnect()
    {
        _client.Disconnect();
        _authWatch?.Cancel();
    }

    private void OpenChat(ChannelInfo chat)
    {
        _currentChatId = chat.Id;
        CurrentChannel = chat.Name;
        OnPropertyChanged(nameof(CurrentChatId));
        if (_cache is not null)
        {
            _cache.Data.LastChatId = chat.Id;
            _cache.Save();
        }

        LoadMessagesFromCache(chat.Id);
        _ = SendRequestAsync(new ClientRequest { T = "chat.open", ChatId = chat.Id });
    }

    private ChannelInfo? FindChannel(string name) =>
        Channels.FirstOrDefault(item => item.Name.Equals((name ?? "").Trim().TrimStart('#'), StringComparison.OrdinalIgnoreCase));

    private static string NormalizeCommandArgument(string? value) =>
        (value ?? "").Replace('\r', ' ').Replace('\n', ' ').Trim();

    private async Task WatchAuthAsync(CancellationToken token)
    {
        try { await Task.Delay(15000, token); }
        catch (OperationCanceledException) { return; }

        if (IsBusy && !IsAuthenticated)
        {
            IsBusy = false;
            ErrorText = "Сервер не ответил. Проверьте адрес, порт и состояние сервера.";
            StatusText = "Нет ответа от сервера";
            _client.Disconnect();
        }
    }

    private void HandleLine(string line)
    {
        if (Dispatcher.UIThread.CheckAccess()) HandleLineCore(line);
        else Dispatcher.UIThread.Post(() => HandleLineCore(line));
    }

    private void HandleLineCore(string line)
    {
        if (string.IsNullOrWhiteSpace(line) || !line.StartsWith('{')) return;

        var ev = Protocol.ParseEvent(line);
        if (ev is null)
        {
            AppLog.Warn("server", "Unparseable JSON event");
            return;
        }

        AppLog.Debug("server", line);

        switch (ev.T)
        {
            case "auth.ok":
                CompleteAuth(ev);
                break;
            case "auth.bye":
                break;
            case "profile":
                if (ev.User is not null) ApplyProfile(ev.User);
                break;
            case "users":
                ApplyUsers(ev.Users ?? new List<UserDto>());
                break;
            case "presence":
                if (!string.IsNullOrWhiteSpace(ev.Username))
                    ApplyPresence(ev.Username!, ev.Status ?? "online");
                break;
            case "workspace.list":
                ApplyWorkspaceList(ev.Workspaces ?? new List<WorkspaceDto>());
                break;
            case "workspace.state":
                ApplyWorkspaceState(ev);
                break;
            case "chat.history":
                ApplyHistory(ev);
                break;
            case "chat.message":
                if (ev.Message is not null) ApplyIncomingMessage(ev.Message);
                break;
            case "dm.list":
                ApplyDmList(ev.Conversations ?? new List<DmConversationDto>());
                break;
            case "dm.history":
                ApplyDmHistory(ev);
                break;
            case "dm.message":
                ApplyIncomingDm(ev);
                break;
            case "board.state":
                ApplyBoardState(ev);
                break;
            case "file.data":
                ApplyFileData(ev.Attachment);
                break;
            case "error":
                HandleServerError(ev.Text ?? "Ошибка сервера.");
                break;
        }
    }

    private void CompleteAuth(ServerEvent ev)
    {
        if (ev.User is null) return;

        _authWatch?.Cancel();
        IsBusy = false;
        ErrorText = "";
        CurrentUser = ev.User.Username;
        CurrentRole = ev.User.Role;
        ApplyProfile(ev.User, selfOnly: true);

        _cache = new LocalCacheStore(CurrentUser);
        _session = new SessionInfo
        {
            Username = CurrentUser,
            Token = ev.Token ?? _session?.Token ?? "",
            Host = _host,
            Port = Port
        };
        if (!string.IsNullOrWhiteSpace(_session.Token)) SessionStore.Save(_session);

        Workspaces.Clear();
        foreach (var workspace in ev.Workspaces ?? new List<WorkspaceDto>())
            Workspaces.Add(ToWorkspaceInfo(workspace));

        IsAuthenticated = true;
        StatusText = "Подключено";
        Login = "";
        Password = "";
        AddHint($"Добро пожаловать, {CurrentDisplayName}!", MessageKind.System);
        RequestUsers();
        RequestDms();

        string? targetId = _cache.Data.LastWorkspaceId;
        var target = Workspaces.FirstOrDefault(item => item.Id == targetId) ?? Workspaces.FirstOrDefault();
        if (target is not null)
            SwitchWorkspace(target.Id);
        else
            AddHint("Вы пока не состоите ни в одном пространстве. Создайте новое кнопкой «＋» на панели пространств.", MessageKind.Hint);

        WorkspacesChanged?.Invoke();
    }

    private void ApplyWorkspaceList(List<WorkspaceDto> list)
    {
        var previous = CurrentWorkspace;

        Workspaces.Clear();
        foreach (var workspace in list) Workspaces.Add(ToWorkspaceInfo(workspace));

        if (previous is not null && IsAuthenticated &&
            !Workspaces.Any(item => item.Id == previous.Id))
        {
            NotificationReceived?.Invoke($"Вы больше не участник пространства «{previous.Name}».");
        }

        if (CurrentWorkspace is null || !Workspaces.Any(item => item.Id == CurrentWorkspace.Id))
        {
            var next = Workspaces.FirstOrDefault();
            if (next is not null)
            {
                SwitchWorkspace(next.Id);
            }
            else
            {
                // Пользователя удалили из последнего пространства — очищаем экран,
                // чтобы не оставались чаты и доска недоступного пространства.
                CurrentWorkspace = null;
                _currentChannel = "";
                _currentChatId = "";
                OnPropertyChanged(nameof(CurrentChannel));
                OnPropertyChanged(nameof(CurrentChatId));
                Channels.Clear();
                Messages.Clear();
                WorkspaceMembers.Clear();
            }
        }
        else
        {
            var updated = Workspaces.First(item => item.Id == CurrentWorkspace.Id);
            CurrentWorkspace = updated;
        }

        WorkspacesChanged?.Invoke();
    }

    private void ApplyWorkspaceState(ServerEvent ev)
    {
        if (ev.Workspace is null) return;

        var workspace = ToWorkspaceInfo(ev.Workspace);
        int index = Workspaces.ToList().FindIndex(item => item.Id == workspace.Id);
        if (index >= 0) Workspaces[index] = workspace;
        else Workspaces.Add(workspace);

        CurrentWorkspace = workspace;
        if (_cache is not null)
        {
            _cache.Data.LastWorkspaceId = workspace.Id;
            _cache.Save();
        }

        Channels.Clear();
        foreach (var chat in ev.Chats ?? new List<ChatDto>())
        {
            Channels.Add(new ChannelInfo
            {
                Id = chat.Id,
                WorkspaceId = chat.WorkspaceId,
                Name = chat.Name,
                Description = chat.Description,
                Kind = chat.Kind
            });
        }

        WorkspaceMembers.Clear();
        foreach (var member in ev.Members ?? new List<MemberDto>())
        {
            WorkspaceMembers.Add(new MemberInfo
            {
                Username = member.Username,
                Name = member.EffectiveName,
                Role = member.Role,
                IsOnline = member.IsOnline,
                Presence = member.Presence
            });
        }

        if (ev.Board is { } board)
        {
            string json = board.GetRawText();
            _cache?.SetBoard(workspace.Id, json);
            BoardStateReceived?.Invoke(workspace.Id, board, ev.BoardVersion ?? 0);
        }

        var current = Channels.FirstOrDefault(chat => chat.Id == _currentChatId)
                      ?? Channels.FirstOrDefault(chat => chat.Id == _cache?.Data.LastChatId)
                      ?? Channels.FirstOrDefault(chat => chat.Kind == "text" && !chat.IsNotifications)
                      ?? Channels.FirstOrDefault(chat => chat.Name.Equals("общий", StringComparison.OrdinalIgnoreCase))
                      ?? Channels.FirstOrDefault(chat => !chat.IsNotifications)
                      ?? Channels.FirstOrDefault();

        if (current is not null)
        {
            bool same = current.Id == _currentChatId;
            if (!same) OpenChat(current);
            else
            {
                LoadMessagesFromCache(current.Id);
                _ = SendRequestAsync(new ClientRequest { T = "chat.open", ChatId = current.Id });
            }
        }

        ChatsChanged?.Invoke();
        WorkspacesChanged?.Invoke();
    }

    private void ApplyHistory(ServerEvent ev)
    {
        if (ev.ChatId is null || _cache is null) return;
        var cached = (ev.Messages ?? new List<MessageDto>()).Select(ToCached).ToList();
        _cache.MergeHistory(ev.ChatId, cached);
        if (ev.ChatId == _currentChatId)
        {
            LoadMessagesFromCache(ev.ChatId);
            foreach (var attachment in cached.SelectMany(message => message.Attachments))
                RequestAttachment(ToAttachmentInfo(attachment));
        }
    }

    private void ApplyIncomingMessage(MessageDto dto)
    {
        var cached = ToCached(dto);
        _cache?.AppendMessage(cached);

        var chat = Channels.FirstOrDefault(item => item.Id == dto.ChatId);
        string chatName = chat?.Name ?? "чат";
        bool isCurrent = dto.ChatId == _currentChatId;

        if (isCurrent)
        {
            if (Messages.All(message => message.Id != cached.Id))
                Messages.Add(ToChatMessage(cached));
        }

        if (!string.Equals(dto.Author, CurrentUser, StringComparison.OrdinalIgnoreCase))
        {
            string author = string.IsNullOrWhiteSpace(dto.AuthorDisplayName) ? dto.Author : dto.AuthorDisplayName;
            string snippet = (dto.Text ?? "").Replace("\n", " ").Trim();
            if (snippet.Length > 70) snippet = snippet[..67] + "…";
            if (snippet.Length == 0 && dto.Attachments.Count > 0) snippet = "📎 вложение";
            NotificationReceived?.Invoke($"{author} · #{chatName}: {snippet}");
        }

        foreach (var attachment in dto.Attachments)
            RequestAttachment(ToAttachmentInfo(attachment));
    }

    private void ApplyDmList(List<DmConversationDto> list)
    {
        string selectedId = _currentDmId;
        string? selectedPeer = CurrentDm?.PeerUsername;

        DmConversations.Clear();
        foreach (var dto in list)
            DmConversations.Add(ToDmConversation(dto));

        if (!string.IsNullOrWhiteSpace(selectedId))
        {
            var match = DmConversations.FirstOrDefault(item => item.Id == selectedId);
            if (match is not null) CurrentDm = match;
        }
        else if (!string.IsNullOrWhiteSpace(selectedPeer))
        {
            var match = DmConversations.FirstOrDefault(item =>
                item.PeerUsername.Equals(selectedPeer, StringComparison.OrdinalIgnoreCase));
            if (match is not null)
            {
                _currentDmId = match.Id;
                CurrentDm = match;
            }
        }

        DmsChanged?.Invoke();
    }

    private void ApplyDmHistory(ServerEvent ev)
    {
        if (ev.Conversation is not null)
        {
            _currentDmId = ev.Conversation.Id;
            var conversation = ToDmConversation(ev.Conversation);
            CurrentDm = conversation;
            int index = DmConversations.ToList().FindIndex(item => item.Id == conversation.Id);
            if (index >= 0) DmConversations[index] = conversation;
        }
        else if (!string.IsNullOrWhiteSpace(ev.ConversationId))
        {
            _currentDmId = ev.ConversationId!;
        }

        DmMessages.Clear();
        foreach (var message in ev.Messages ?? new List<MessageDto>())
            DmMessages.Add(ToChatMessage(ToCached(message)));

        DmsChanged?.Invoke();
    }

    private void ApplyIncomingDm(ServerEvent ev)
    {
        if (ev.Message is null) return;
        var dto = ev.Message;
        string conversationId = string.IsNullOrWhiteSpace(ev.ConversationId) ? dto.ChatId : ev.ConversationId!;
        bool own = dto.Author.Equals(CurrentUser, StringComparison.OrdinalIgnoreCase);

        if (conversationId == _currentDmId)
        {
            if (DmMessages.All(message => message.Id != dto.Id))
                DmMessages.Add(ToChatMessage(ToCached(dto)));
            if (!own)
                _ = SendRequestAsync(new ClientRequest { T = "dm.read", ConversationId = _currentDmId });
        }
        else if (!own)
        {
            var conversation = DmConversations.FirstOrDefault(item => item.Id == conversationId);
            string author = string.IsNullOrWhiteSpace(dto.AuthorDisplayName) ? dto.Author : dto.AuthorDisplayName;
            string name = conversation?.DisplayName ?? author;
            string snippet = (dto.Text ?? "").Replace("\n", " ").Trim();
            if (snippet.Length > 70) snippet = snippet[..67] + "…";
            if (snippet.Length == 0 && dto.Attachments.Count > 0) snippet = "📎 вложение";
            NotificationReceived?.Invoke($"{name}: {snippet}");
        }

        foreach (var attachment in dto.Attachments)
            RequestAttachment(ToAttachmentInfo(attachment));

        DmsChanged?.Invoke();
    }

    private DmConversation ToDmConversation(DmConversationDto dto) => new()
    {
        Id = dto.Id,
        PeerUsername = dto.PeerUsername,
        PeerName = string.IsNullOrWhiteSpace(dto.PeerDisplayName) ? dto.PeerUsername : dto.PeerDisplayName.Trim(),
        PeerRole = dto.PeerRole,
        PeerIsOnline = dto.PeerIsOnline,
        PeerPresence = dto.PeerPresence,
        LastText = dto.LastText,
        LastAuthor = dto.LastAuthor,
        LastAuthorIsSelf = !string.IsNullOrWhiteSpace(dto.LastAuthor) &&
                           dto.LastAuthor.Equals(CurrentUser, StringComparison.OrdinalIgnoreCase),
        LastMessageAt = ParseIsoDate(dto.LastMessageAt),
        CreatedAt = ParseIsoDate(dto.CreatedAt) ?? DateTime.Now,
        Unread = dto.Unread
    };

    private static DateTime? ParseIsoDate(string? value) =>
        DateTime.TryParse(value, null, System.Globalization.DateTimeStyles.RoundtripKind, out var parsed)
            ? parsed.ToLocalTime()
            : null;

    private void ApplyBoardState(ServerEvent ev)
    {
        if (ev.WorkspaceId is null || ev.Board is null) return;
        _cache?.SetBoard(ev.WorkspaceId, ev.Board.Value.GetRawText());
        if (CurrentWorkspace?.Id == ev.WorkspaceId)
            BoardStateReceived?.Invoke(ev.WorkspaceId, ev.Board.Value, ev.Version ?? 0);
    }

    private void ApplyFileData(AttachmentDto? dto)
    {
        if (dto is null || string.IsNullOrWhiteSpace(dto.Base64)) return;
        try
        {
            string path = PulsePaths.AttachmentPath(dto.Id, dto.Name);
            File.WriteAllBytes(path, Convert.FromBase64String(dto.Base64));
            _attachmentRequests.Remove(dto.Id);
            if (_pendingOpenAttachmentId == dto.Id)
            {
                _pendingOpenAttachmentId = null;
                OpenFile(path);
            }
        }
        catch (Exception ex)
        {
            AddHint($"Не удалось сохранить файл: {ex.Message}", MessageKind.Error);
        }
    }

    private void ApplyUsers(List<UserDto> users)
    {
        var online = new List<OnlineUser>();
        var offline = new List<OnlineUser>();

        foreach (var user in users)
        {
            bool self = user.Username.Equals(CurrentUser, StringComparison.OrdinalIgnoreCase);
            var presence = self ? SelfPresence : ParsePresence(user.Presence, user.IsOnline);
            var item = new OnlineUser
            {
                Username = user.Username,
                Name = string.IsNullOrWhiteSpace(user.DisplayName) ? user.Username : user.DisplayName.Trim(),
                Role = user.Role,
                IsSelf = self,
                Presence = presence
            };

            if (presence == UserPresence.Offline) offline.Add(item);
            else online.Add(item);
        }

        online.Sort(CompareUsers);
        offline.Sort(CompareUsers);

        OnlineUsers.Clear();
        foreach (var user in online) OnlineUsers.Add(user);
        OfflineUsers.Clear();
        foreach (var user in offline) OfflineUsers.Add(user);
    }

    private void ApplyPresence(string username, string status)
    {
        var items = OnlineUsers.Concat(OfflineUsers).FirstOrDefault(user => user.Username.Equals(username, StringComparison.OrdinalIgnoreCase));
        if (items is null) return;

        bool self = username.Equals(CurrentUser, StringComparison.OrdinalIgnoreCase);
        var presence = self ? SelfPresence : ParsePresence(status, status != "offline" && status != "invisible");
        var replacement = new OnlineUser
        {
            Username = items.Username,
            Name = items.Name,
            Role = items.Role,
            IsSelf = self,
            Presence = presence
        };

        if (presence == UserPresence.Offline)
        {
            OnlineUsers.Remove(items);
            if (OfflineUsers.All(user => !user.Username.Equals(username, StringComparison.OrdinalIgnoreCase)))
                OfflineUsers.Add(replacement);
        }
        else
        {
            OfflineUsers.Remove(items);
            int index = OnlineUsers.ToList().FindIndex(user => user.Username.Equals(username, StringComparison.OrdinalIgnoreCase));
            if (index >= 0) OnlineUsers[index] = replacement;
            else OnlineUsers.Add(replacement);
        }

        int memberIndex = WorkspaceMembers.ToList().FindIndex(member =>
            member.Username.Equals(username, StringComparison.OrdinalIgnoreCase));
        if (memberIndex >= 0)
        {
            var member = WorkspaceMembers[memberIndex];
            WorkspaceMembers[memberIndex] = new MemberInfo
            {
                Username = member.Username,
                Name = member.Name,
                Role = member.Role,
                IsOnline = presence != UserPresence.Offline,
                Presence = presence switch
                {
                    UserPresence.DoNotDisturb => "dnd",
                    UserPresence.Offline => "offline",
                    _ => "online"
                }
            };
        }
    }

    private void RebuildSelfPresence()
    {
        int index = OnlineUsers.ToList().FindIndex(user => user.IsSelf);
        var offlineIndex = OfflineUsers.ToList().FindIndex(user => user.IsSelf);
        var source = index >= 0 ? OnlineUsers[index] : offlineIndex >= 0 ? OfflineUsers[offlineIndex] : null;
        if (source is null) return;

        var replacement = new OnlineUser
        {
            Username = source.Username,
            Name = source.Name,
            Role = source.Role,
            IsSelf = true,
            Presence = SelfPresence
        };

        if (SelfPresence == UserPresence.Offline)
        {
            if (index >= 0) OnlineUsers.RemoveAt(index);
            if (offlineIndex >= 0) OfflineUsers[offlineIndex] = replacement;
            else OfflineUsers.Add(replacement);
        }
        else
        {
            if (offlineIndex >= 0) OfflineUsers.RemoveAt(offlineIndex);
            if (index >= 0) OnlineUsers[index] = replacement;
            else OnlineUsers.Add(replacement);
        }
    }

    private static UserPresence ParsePresence(string? presence, bool isOnline)
    {
        return (presence ?? "").ToLowerInvariant() switch
        {
            "dnd" => UserPresence.DoNotDisturb,
            "invisible" or "offline" => UserPresence.Offline,
            _ => isOnline ? UserPresence.Online : UserPresence.Offline
        };
    }

    private static string PresenceToWire(UserPresence presence) => presence switch
    {
        UserPresence.DoNotDisturb => "dnd",
        UserPresence.Offline => "invisible",
        _ => "online"
    };

    private void ApplyProfile(UserDto dto, bool selfOnly = false)
    {
        var profile = new UserProfile
        {
            Username = dto.Username,
            DisplayName = dto.DisplayName,
            Bio = dto.Bio,
            CustomStatus = dto.CustomStatus,
            AvatarEmoji = dto.AvatarEmoji,
            AccentColor = dto.AccentColor,
            BannerColor = dto.BannerColor,
            Role = dto.Role,
            IsOnline = dto.IsOnline,
            IsSelf = dto.Username.Equals(CurrentUser, StringComparison.OrdinalIgnoreCase)
        };

        if (profile.IsSelf)
        {
            ApplySelfProfile(profile);
        }
        else if (selfOnly)
        {
            return;
        }

        int memberIndex = WorkspaceMembers.ToList().FindIndex(member =>
            member.Username.Equals(dto.Username, StringComparison.OrdinalIgnoreCase));
        if (memberIndex >= 0)
        {
            var member = WorkspaceMembers[memberIndex];
            WorkspaceMembers[memberIndex] = new MemberInfo
            {
                Username = member.Username,
                Name = string.IsNullOrWhiteSpace(dto.DisplayName) ? member.Name : dto.DisplayName.Trim(),
                Role = member.Role,
                IsOnline = dto.IsOnline,
                Presence = string.IsNullOrWhiteSpace(dto.Presence) ? member.Presence : dto.Presence
            };
        }

        ProfileReceived?.Invoke(profile);
    }

    private void ApplySelfProfile(UserProfile profile)
    {
        profile.IsSelf = true;
        OwnProfile = profile;
        if (!string.IsNullOrWhiteSpace(profile.Role)) CurrentRole = profile.Role;
        if (profile.CustomStatus.Contains("[dnd]", StringComparison.OrdinalIgnoreCase))
            _selfPresence = UserPresence.DoNotDisturb;
        else if (profile.CustomStatus.Contains("[offline]", StringComparison.OrdinalIgnoreCase))
            _selfPresence = UserPresence.Offline;
        else if (profile.CustomStatus.Contains("[online]", StringComparison.OrdinalIgnoreCase))
            _selfPresence = UserPresence.Online;
        OnPropertyChanged(nameof(SelfPresence));
        RebuildSelfPresence();
        ProfileReceived?.Invoke(profile);
    }

    private void HandleServerError(string text)
    {
        if (!IsAuthenticated)
        {
            _authWatch?.Cancel();
            IsBusy = false;
            ErrorText = text;
            StatusText = "Ошибка авторизации";
            if (text.Contains("Сессия", StringComparison.OrdinalIgnoreCase))
                SessionStore.Clear();
            _client.Disconnect();
            return;
        }

        AddHint(text, MessageKind.Error);
        NotificationReceived?.Invoke(text);
    }

    private void LoadMessagesFromCache(string chatId)
    {
        Messages.Clear();
        if (_cache is null) return;
        foreach (var message in _cache.GetMessages(chatId).TakeLast(500))
            Messages.Add(ToChatMessage(message));
    }

    private static CachedMessage ToCached(MessageDto dto) => new()
    {
        Id = dto.Id,
        ChatId = dto.ChatId,
        Author = dto.Author,
        AuthorDisplayName = dto.AuthorDisplayName,
        Text = dto.Text,
        CreatedAt = dto.CreatedAt,
        Attachments = dto.Attachments.Select(attachment => new CachedAttachment
        {
            Id = attachment.Id,
            Name = attachment.Name,
            Size = attachment.Size
        }).ToList()
    };

    private ChatMessage ToChatMessage(CachedMessage message)
    {
        DateTime time = DateTime.TryParse(message.CreatedAt, null,
            System.Globalization.DateTimeStyles.RoundtripKind, out var parsed)
            ? parsed.ToLocalTime()
            : DateTime.Now;
        bool own = !string.IsNullOrWhiteSpace(CurrentUser) &&
                   message.Author.Equals(CurrentUser, StringComparison.OrdinalIgnoreCase);
        return new ChatMessage
        {
            Id = message.Id,
            ChatId = message.ChatId,
            Author = string.IsNullOrWhiteSpace(message.AuthorDisplayName) ? message.Author : message.AuthorDisplayName,
            AuthorUsername = message.Author,
            Text = message.Text,
            IsOwn = own,
            Kind = MessageKind.Chat,
            Time = time,
            Attachments = message.Attachments.Select(ToAttachmentInfo).ToList()
        };
    }

    private static AttachmentInfo ToAttachmentInfo(AttachmentDto dto) => new()
    {
        Id = dto.Id,
        Name = dto.Name,
        Size = dto.Size
    };

    private static AttachmentInfo ToAttachmentInfo(CachedAttachment dto) => new()
    {
        Id = dto.Id,
        Name = dto.Name,
        Size = dto.Size
    };

    private static WorkspaceInfo ToWorkspaceInfo(WorkspaceDto dto) => new()
    {
        Id = dto.Id,
        Name = dto.Name,
        Description = dto.Description,
        Owner = dto.Owner,
        Role = dto.Role,
        MemberCount = dto.MemberCount
    };

    private static int CompareUsers(OnlineUser a, OnlineUser b)
    {
        int byPresence = a.Presence.CompareTo(b.Presence);
        if (byPresence != 0) return byPresence;
        int byRole = b.IsAdmin.CompareTo(a.IsAdmin);
        return byRole != 0 ? byRole : StringComparer.OrdinalIgnoreCase.Compare(a.Name, b.Name);
    }

    private static void OpenFile(string path)
    {
        try
        {
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            AppLog.Warn("file", $"Open failed: {ex.Message}");
        }
    }

    private async Task SendRequestAsync(ClientRequest request)
    {
        if (!_client.IsConnected) return;
        try
        {
            string line = Protocol.Serialize(request);
            AppLog.Debug("net", "OUT " + (request.T == "chat.send" ? "chat.send" : line));
            await _client.SendAsync(line);
        }
        catch (Exception ex)
        {
            AddHint($"Не удалось отправить: {ex.Message}", MessageKind.Error);
        }
    }

    private void OnDisconnected()
    {
        if (!IsAuthenticated && !IsBusy) return;
        if (Dispatcher.UIThread.CheckAccess()) OnDisconnectedCore();
        else Dispatcher.UIThread.Post(OnDisconnectedCore);
    }

    private void OnDisconnectedCore()
    {
        ResetSessionState("Соединение потеряно", "Соединение с сервером завершено.");
        AddHint("Соединение с сервером завершено.", MessageKind.Error);
        AppLog.Warn("net", "Connection lost, session state reset");
    }

    private void ResetSessionState(string status, string error)
    {
        _authWatch?.Cancel();
        _client.Disconnect();
        IsAuthenticated = false;
        IsBusy = false;
        CurrentUser = "";
        CurrentRole = "";
        OwnProfile = null;
        CurrentWorkspace = null;
        _currentChannel = "";
        _currentChatId = "";
        _session = null;
        OnlineUsers.Clear();
        OfflineUsers.Clear();
        Channels.Clear();
        Messages.Clear();
        Workspaces.Clear();
        WorkspaceMembers.Clear();
        DmConversations.Clear();
        DmMessages.Clear();
        _currentDmId = "";
        CurrentDm = null;
        SelfPresence = UserPresence.Online;
        StatusText = status;
        ErrorText = error;
        OnPropertyChanged(nameof(CurrentChannel));
        OnPropertyChanged(nameof(CurrentChatId));
        WorkspacesChanged?.Invoke();
        ChatsChanged?.Invoke();
        DmsChanged?.Invoke();
    }

    private void AddMessage(ChatMessage message) => Messages.Add(message);

    private void AddHint(string text, MessageKind kind) => AddMessage(new ChatMessage { Text = text, Kind = kind });

    private void Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        OnPropertyChanged(name);
    }

    private void OnPropertyChanged([CallerMemberName] string? name = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        StateChanged?.Invoke(this, EventArgs.Empty);
    }
}
