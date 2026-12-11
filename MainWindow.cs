using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
using Avalonia.Threading;
using System.Text.Json;

namespace _18._11._26_client_CrossPlatform;

public sealed partial class MainWindow : Window
{
    private const string TaskDragFormat = "pulse/task-id";

    private readonly MainViewModel _vm = new();
    private readonly TaskBoard _board = TaskBoard.Load();
    private readonly DispatcherTimer _toastTimer = new() { Interval = TimeSpan.FromSeconds(4) };

    private bool _registerMode;
    private string _lastError = "";
    private bool _tasksMode;
    private bool _friendsMode;
    private bool _dmMode;
    private bool _membersVisible = true;
    private string _memberFilter = "";
    private string _friendsFilter = "";
    private ContextMode _contextMode = ContextMode.Members;
    private string? _selectedTaskId;
    private ChatMessage? _replyTarget;
    private readonly List<(string Name, string Path)> _attachments = new();

    private Grid _authView = null!;
    private Grid _chatView = null!;
    private Grid _workspaceGrid = null!;
    private Grid? _mainArea;
    private Control? _mainHeader;
    private Control _chatPanel = null!;
    private Control _tasksPanel = null!;
    private Control _friendsPanel = null!;
    private Control _dmPanel = null!;
    private ScrollViewer? _dmScroll;
    private ItemsControl? _dmFeed;
    private Border? _dmEmptyState;
    private TextBlock? _dmEmptyHint;
    private TextBox? _dmInput;
    private ContentControl? _dmAvatarHost;
    private TextBlock? _dmHeaderTitle;
    private TextBlock? _dmHeaderSubtitle;
    private Button? _dmComposerButton;
    private Border _contextPanel = null!;
    private ContentControl _contextHost = null!;
    private Control? _membersPanelRoot;
    private TextBox? _memberSearchBox;
    private StackPanel? _memberListHost;
    private StackPanel? _friendsListHost;
    private TextBox? _friendsSearchBox;
    private Button? _homeButton;

    private enum ContextMode
    {
        Friends,
        Members
    }

    private TextBlock _authTitle = null!;
    private TextBlock _authSubtitle = null!;
    private TextBlock _authError = null!;
    private TextBlock _authActionText = null!;
    private Button _tabLogin = null!;
    private Button _tabRegister = null!;
    private Button _authAction = null!;
    private TextBox _loginField = null!;
    private TextBox _passwordField = null!;
    private TextBox _hostField = null!;
    private TextBox _portField = null!;
    private readonly double _authCardWidth;

    private TextBlock _chatStatus = null!;
    private TextBlock _channelGlyph = null!;
    private TextBlock _channelTitle = null!;
    private TextBlock _channelTopic = null!;
    private TextBlock _onlineCount = null!;
    private TextBlock _onlineHeader = null!;
    private TextBlock _serverTitle = null!;
    private TextBlock _taskBadge = null!;
    private TextBlock _statusDot = null!;
    private TextBlock _currentUserName = null!;
    private TextBlock _currentUserRole = null!;
    private ContentControl _meAvatarHost = null!;
    private ContentControl? _sidebarHost;
    private Control? _teamChannels;
    private Control? _personalSidebar;
    private StackPanel? _personalChatsHost;
    private StackPanel? _personalFriendsHost;
    private TextBox? _personalSearch;

    private readonly Dictionary<string, Button> _channelButtons = new(StringComparer.OrdinalIgnoreCase);
    private StackPanel _workspaceRailHost = null!;
    private StackPanel _sprintHost = null!;
    private StackPanel _boardHost = null!;

    private ScrollViewer _messagesScroll = null!;
    private ItemsControl _messageFeed = null!;
    private Control _emptyChatState = null!;
    private TextBlock _emptyChatHint = null!;
    private TextBox _messageInput = null!;
    private Border _replyBanner = null!;
    private TextBlock _replyName = null!;
    private Border _attachBar = null!;
    private StackPanel _attachChips = null!;
    private Button _jumpToBottomButton = null!;

    private Button _tabTasks = null!;

    private Border _toast = null!;
    private TextBlock _toastText = null!;

    private AdminConsoleWindow? _adminConsoleWindow;
    private CommandHelpWindow? _helpWindow;
    private ProfileWindow? _profileWindow;
    private string? _profileWindowUsername;
    private ProfileEditorWindow? _profileEditorWindow;
    private ChannelConstructorWindow? _channelConstructorWindow;
    private UserSettingsWindow? _userSettingsWindow;
    private ServerSettingsWindow? _serverSettingsWindow;
    private string? _pendingProfile;
    private string? _boardWorkspaceId;
    private readonly ServerSettingsData _serverData = new();

    private bool _followTail = true;
    private bool _scrollScheduled;
    private double _lastScrollOffset;

    private string Actor => string.IsNullOrWhiteSpace(_vm.CurrentDisplayName) ? "Вы" : _vm.CurrentDisplayName;
    private TaskCard? SelectedTask => _selectedTaskId is null
        ? null
        : _board.Tasks.FirstOrDefault(task => task.Id == _selectedTaskId);

    public MainWindow()
    {
        Title = "Pulse Workspace";

        double availableWidth = 1440;
        double availableHeight = 900;
        var screen = Screens.Primary;
        if (screen is not null)
        {
            double scale = screen.Scaling > 0 ? screen.Scaling : 1;
            availableWidth = Math.Max(1040, screen.WorkingArea.Width / scale - 24);
            availableHeight = Math.Max(640, screen.WorkingArea.Height / scale - 24);
        }

        Width = Math.Min(1800, availableWidth);
        Height = Math.Min(900, availableHeight);
        MinWidth = Math.Min(1040, Width);
        MinHeight = Math.Min(640, Height);
        _authCardWidth = Math.Min(960, Width - 56);
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        UiTheme.Apply(_vm.Theme);
        Background = UiTheme.S(UiTheme.Surface);
        RequestedThemeVariant = UiTheme.Variant;
        DataContext = _vm;

        _selectedTaskId = _board.Tasks.FirstOrDefault(task => task.Status == TaskStatus.InProgress)?.Id;

        _vm.StateChanged += (_, _) => Dispatcher.UIThread.Post(RefreshUi);
        _vm.Messages.CollectionChanged += (_, _) =>
        {
            ScheduleAutoScroll();
            UpdateEmptyChatState();
        };
        _vm.Channels.CollectionChanged += (_, _) => Dispatcher.UIThread.Post(RefreshUi);
        _vm.CommandHelpRequested += (_, _) => OpenCommandHelp();
        _vm.ProfileReceived += OnProfileReceived;
        _vm.WorkspacesChanged += () => Dispatcher.UIThread.Post(() =>
        {
            RebuildWorkspaceRail();
            string? workspaceId = _vm.CurrentWorkspace?.Id;
            if (workspaceId != _boardWorkspaceId)
            {
                // Нельзя показывать задачи предыдущего пространства, пока не пришла его доска.
                _boardWorkspaceId = workspaceId;
                _board.ApplyJson("{\"tasks\":[],\"sprint\":null}");
                _selectedTaskId = null;
                RenderSprint();
                RenderBoard();
                RenderContext();
                UpdateHeader();
            }
            RefreshUi();
        });
        _vm.NotificationReceived += text => Dispatcher.UIThread.Post(() => Toast(text));
        _vm.BoardStateReceived += OnBoardStateReceived;
        _vm.DmsChanged += () => Dispatcher.UIThread.Post(() =>
        {
            RefreshPersonalSidebar();
            if (_dmMode) RefreshDmView();
            if (_friendsMode) RefreshFriendsHome();
        });

        _board.Changed += (_, _) => Dispatcher.UIThread.Post(() =>
        {
            RenderSprint();
            RenderBoard();
            if (_tasksMode) RenderContext();
            UpdateHeader();
            if (_taskBadge is not null) _taskBadge.Text = _board.TotalCount.ToString();
            _vm.SaveBoard(_board);
        });

        _toastTimer.Tick += (_, _) =>
        {
            _toast.IsVisible = false;
            _toastTimer.Stop();
        };

        Content = BuildRoot();
        AddHandler(KeyDownEvent, OnGlobalHotkey, RoutingStrategies.Tunnel);
        RefreshUi();
        _ = RestoreSessionAsync();
        AppLog.Info("ui", "Main window ready");
    }

    private async Task RestoreSessionAsync()
    {
        try
        {
            bool restored = await _vm.TryRestoreSessionAsync();
            if (!restored)
            {
                var saved = SessionStore.Load();
                if (saved is not null)
                {
                    _loginField.Text = saved.Username;
                    _hostField.Text = saved.Host;
                    _portField.Text = saved.Port.ToString();
                }
            }
        }
        catch (Exception ex)
        {
            AppLog.Warn("auth", "Session restore failed: " + ex.Message);
        }
    }

    private void OnBoardStateReceived(string workspaceId, JsonElement board, long version)
    {
        Dispatcher.UIThread.Post(() =>
        {
            if (_vm.CurrentWorkspace?.Id != workspaceId) return;
            _boardWorkspaceId = workspaceId;
            _board.ApplyJson(board.GetRawText());
            if (_selectedTaskId is not null && _board.Tasks.All(task => task.Id != _selectedTaskId))
                _selectedTaskId = null;
            RenderSprint();
            RenderBoard();
            if (_tasksMode) RenderContext();
            UpdateHeader();
        });
    }

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        _toastTimer.Stop();
        _vm.Disconnect();
        AppLog.Info("ui", "Main window closing");
        base.OnClosing(e);
    }

    /// <summary>Скрытая админ-панель: Ctrl+Shift+A. В интерфейсе нет кнопки и поля команд.</summary>
    private void OnGlobalHotkey(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.A) return;
        if (e.KeyModifiers != (KeyModifiers.Control | KeyModifiers.Shift)) return;

        e.Handled = true;
        if (!_vm.IsAuthenticated || !_vm.IsAdmin)
        {
            AppLog.Warn("admin", "Admin hotkey denied: insufficient rights");
            return;
        }

        AppLog.Info("admin", $"Admin panel opened by {_vm.CurrentUser}");
        OpenAdminConsole();
    }

    private Control BuildRoot()
    {
        var root = new Grid { Background = UiTheme.S(UiTheme.Surface) };

        _authView = BuildAuthView();
        _chatView = BuildChatView();
        _chatView.IsVisible = false;

        root.Children.Add(_authView);
        root.Children.Add(_chatView);

        _toast = new Border
        {
            Background = UiTheme.S(248, UiTheme.Panel.R, UiTheme.Panel.G, UiTheme.Panel.B),
            BorderBrush = UiTheme.S(UiTheme.Violet),
            BorderThickness = new Thickness(0, 0, 0, 2),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(16, 10),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(0, 18, 0, 0),
            BoxShadow = UiTheme.CardShadow(140, 26),
            IsVisible = false
        };
        _toastText = new TextBlock
        {
            FontFamily = UiTheme.Font,
            FontSize = 12,
            Foreground = UiTheme.S(UiTheme.Text)
        };
        _toast.Child = _toastText;
        _toast.SetValue(Panel.ZIndexProperty, 200);
        root.Children.Add(_toast);

        return root;
    }

    // ------------------------------------------------------------------ Авторизация

    private Grid BuildAuthView()
    {
        var wrapper = new Grid { Margin = new Thickness(24) };

        var card = new Border
        {
            Width = _authCardWidth,
            MaxWidth = 960,
            HorizontalAlignment = HorizontalAlignment.Center,
            CornerRadius = new CornerRadius(16),
            Background = UiTheme.S(UiTheme.Panel),
            BorderBrush = UiTheme.S(UiTheme.Stroke),
            BorderThickness = new Thickness(1),
            BoxShadow = UiTheme.CardShadow(180, 60),
            ClipToBounds = true
        };

        var columns = new Grid { ColumnDefinitions = new ColumnDefinitions("1.02*,1*") };
        columns.Children.Add(BuildAuthBrand());

        var form = BuildAuthForm();
        Grid.SetColumn(form, 1);
        columns.Children.Add(form);

        card.Child = columns;

        var scroller = new ScrollViewer
        {
            Content = card,
            HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        wrapper.Children.Add(scroller);
        return wrapper;
    }

    private static Control BuildAuthBrand()
    {
        var panel = new Border
        {
            Background = UiTheme.Brand(),
            Padding = new Thickness(34, 30)
        };

        var grid = new Grid { RowDefinitions = new RowDefinitions("Auto,*,Auto") };

        var logoRow = new StackPanel { Orientation = Orientation.Horizontal };
        var logo = new Border
        {
            Width = 44,
            Height = 44,
            CornerRadius = new CornerRadius(12),
            Background = UiTheme.S(UiTheme.Yellow),
            Child = LineIcon("M13 2 4 14h7l-1 8 9-12h-7l1-8Z", 22, UiTheme.S(UiTheme.Rail))
        };
        logoRow.Children.Add(logo);
        logoRow.Children.Add(new TextBlock
        {
            Text = "PULSE",
            FontFamily = UiTheme.Font,
            FontSize = 16,
            FontWeight = FontWeight.Bold,
            Foreground = UiTheme.S(Colors.White),
            Margin = new Thickness(12, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center
        });
        logoRow.Children.Add(new TextBlock
        {
            Text = "WORKSPACE",
            FontFamily = UiTheme.Font,
            FontSize = 9.5,
            FontWeight = FontWeight.SemiBold,
            Foreground = UiTheme.S(UiTheme.Yellow),
            Margin = new Thickness(8, 2, 0, 0),
            VerticalAlignment = VerticalAlignment.Center
        });
        grid.Children.Add(logoRow);

        var middle = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        middle.Children.Add(new TextBlock
        {
            Text = "Чат и задачи\nбез переключения",
            FontFamily = UiTheme.Font,
            FontSize = 32,
            FontWeight = FontWeight.Bold,
            LineHeight = 39,
            Foreground = UiTheme.S(Colors.White)
        });
        middle.Children.Add(new TextBlock
        {
            Text = "Обсуждайте в каналах, превращайте сообщения\nв задачи и ведите спринт на одной доске.",
            FontFamily = UiTheme.Font,
            FontSize = 12.5,
            LineHeight = 20,
            Foreground = UiTheme.S(206, 228, 221),
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 14, 0, 0)
        });

        var features = new StackPanel { Margin = new Thickness(0, 16, 0, 0) };
        features.Children.Add(FeatureRow("M21 15a4 4 0 0 1-4 4H8l-5 3V7a4 4 0 0 1 4-4h10a4 4 0 0 1 4 4Z", "Каналы и живой чат"));
        features.Children.Add(FeatureRow("M9 3v18M15 3v18M3 9h18M3 15h18", "Канбан и спринты"));
        features.Children.Add(FeatureRow("M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2M9 11a4 4 0 1 0 0-8 4 4 0 0 0 0 8Z", "Команда и статусы"));
        middle.Children.Add(features);
        grid.Children.Add(middle);
        Grid.SetRow(middle, 1);

        var preview = new Border
        {
            Background = UiTheme.S(36, 255, 255, 255),
            CornerRadius = new CornerRadius(12),
            BorderBrush = UiTheme.S(60, 255, 255, 255),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(14, 12)
        };
        var previewStack = new StackPanel();
        previewStack.Children.Add(MiniMessage("Анна", "Нужен экран пустого состояния", false));
        previewStack.Children.Add(MiniMessage("Вы", "Создала задачу T-102 🚀", true));
        preview.Child = previewStack;
        grid.Children.Add(preview);
        Grid.SetRow(preview, 2);

        panel.Child = grid;
        return panel;
    }

    private static Control FeatureRow(string icon, string text)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
        var badge = new Border
        {
            Width = 30,
            Height = 30,
            CornerRadius = new CornerRadius(8),
            Background = UiTheme.S(UiTheme.Yellow, 38),
            Child = LineIcon(icon, 15, UiTheme.S(UiTheme.Yellow))
        };
        row.Children.Add(badge);
        row.Children.Add(new TextBlock
        {
            Text = text,
            FontFamily = UiTheme.Font,
            FontSize = 12,
            Foreground = UiTheme.S(Colors.White),
            Margin = new Thickness(11, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center
        });
        return row;
    }

    private static Control MiniMessage(string author, string text, bool own)
    {
        var row = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = own ? HorizontalAlignment.Right : HorizontalAlignment.Left,
            Margin = new Thickness(0, 0, 0, 8)
        };
        var bubble = new Border
        {
            Background = own ? UiTheme.Gradient(UiTheme.Violet, UiTheme.Blue) : UiTheme.S(52, 255, 255, 255),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(11, 7),
            Child = new TextBlock
            {
                Text = $"{author}: {text}",
                FontFamily = UiTheme.Font,
                FontSize = 11,
                Foreground = UiTheme.S(Colors.White)
            }
        };
        if (own)
        {
            row.Children.Add(bubble);
        }
        else
        {
            row.Children.Add(UiTheme.Avatar(author, 24));
            bubble.Margin = new Thickness(8, 0, 0, 0);
            row.Children.Add(bubble);
        }
        return row;
    }

    private Control BuildAuthForm()
    {
        var panel = new Border { Background = UiTheme.S(UiTheme.SurfaceLight), Padding = new Thickness(36, 28) };
        var stack = new StackPanel();

        _authTitle = new TextBlock
        {
            FontFamily = UiTheme.Font,
            FontSize = 25,
            FontWeight = FontWeight.Bold,
            Foreground = UiTheme.S(UiTheme.Text)
        };
        _authSubtitle = new TextBlock
        {
            FontFamily = UiTheme.Font,
            FontSize = 12,
            Foreground = UiTheme.S(UiTheme.Muted),
            Margin = new Thickness(0, 6, 0, 0)
        };
        stack.Children.Add(_authTitle);
        stack.Children.Add(_authSubtitle);

        var tabBackground = new Border
        {
            Height = 42,
            CornerRadius = new CornerRadius(8),
            Background = UiTheme.S(UiTheme.Surface),
            Margin = new Thickness(0, 18, 0, 14)
        };
        var tabs = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*") };
        _tabLogin = AuthTabButton("Вход");
        _tabRegister = AuthTabButton("Регистрация");
        Grid.SetColumn(_tabRegister, 1);
        _tabLogin.Click += (_, _) => SetRegisterMode(false);
        _tabRegister.Click += (_, _) => SetRegisterMode(true);
        tabs.Children.Add(_tabLogin);
        tabs.Children.Add(_tabRegister);
        tabBackground.Child = tabs;
        stack.Children.Add(tabBackground);

        _loginField = MakeTextBox("Введите логин");
        stack.Children.Add(Labeled("ЛОГИН", _loginField));

        _passwordField = new TextBox
        {
            Watermark = "Введите пароль",
            PasswordChar = '●',
            RevealPassword = false,
            Height = 44,
            FontFamily = UiTheme.Font,
            FontSize = 13.5,
            Background = UiTheme.S(UiTheme.Rail),
            BorderBrush = UiTheme.S(UiTheme.Stroke),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(12, 0),
            Foreground = UiTheme.S(UiTheme.Text),
            CaretBrush = UiTheme.S(UiTheme.Violet),
            Margin = new Thickness(0, 10, 0, 0)
        };
        stack.Children.Add(Labeled("ПАРОЛЬ", _passwordField));

        _authError = new TextBlock
        {
            FontFamily = UiTheme.Font,
            FontSize = 11,
            Foreground = UiTheme.S(UiTheme.Error),
            TextWrapping = TextWrapping.Wrap,
            MinHeight = 22,
            Margin = new Thickness(0, 10, 0, 0)
        };
        stack.Children.Add(_authError);

        _authAction = AccentButton("Войти");
        _authActionText = (TextBlock)_authAction.Content!;
        _authAction.Height = 44;
        _authAction.Click += async (_, _) => await DoAuthAsync();
        stack.Children.Add(_authAction);

        stack.Children.Add(new Border
        {
            Height = 1,
            Background = UiTheme.S(UiTheme.Stroke),
            Margin = new Thickness(0, 16, 0, 12)
        });

        stack.Children.Add(new TextBlock
        {
            Text = "АДРЕС СЕРВЕРА",
            FontFamily = UiTheme.Font,
            FontSize = 9.5,
            FontWeight = FontWeight.SemiBold,
            Foreground = UiTheme.S(UiTheme.Muted),
            Margin = new Thickness(0, 0, 0, 7)
        });

        var endpointRow = new Grid { ColumnDefinitions = new ColumnDefinitions("1.6*,0.7*") };
        _hostField = MakeTextBox("127.0.0.1");
        _hostField.Text = _vm.Host;
        _portField = MakeTextBox("5000");
        _portField.Text = _vm.Port.ToString();
        Grid.SetColumn(_portField, 1);
        endpointRow.Children.Add(_hostField);
        endpointRow.Children.Add(_portField);
        stack.Children.Add(endpointRow);

        stack.Children.Add(new TextBlock
        {
            Text = "Несколько адресов можно перечислить через ; — клиент попробует каждый.",
            FontFamily = UiTheme.Font,
            FontSize = 10,
            Foreground = UiTheme.S(UiTheme.Faint),
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 8, 0, 0)
        });

        _loginField.KeyDown += OnAuthKeyDown;
        _passwordField.KeyDown += OnAuthKeyDown;
        _hostField.KeyDown += OnAuthKeyDown;
        _portField.KeyDown += OnAuthKeyDown;

        panel.Child = stack;
        SetRegisterMode(false);
        return panel;
    }

    private void OnAuthKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        e.Handled = true;
        _ = DoAuthAsync();
    }

    private async Task DoAuthAsync()
    {
        _vm.Host = _hostField.Text ?? "";
        _vm.Port = int.TryParse(_portField.Text?.Trim(), out int port) ? port : -1;
        _vm.Login = _loginField.Text ?? "";
        _vm.Password = _passwordField.Text ?? "";
        await _vm.SignInAsync(_registerMode);
    }

    private void SetRegisterMode(bool register)
    {
        _registerMode = register;
        _authTitle.Text = register ? "Создать аккаунт" : "С возвращением";
        _authSubtitle.Text = register
            ? "Новый участник появится в команде сразу после входа."
            : "Войдите, чтобы продолжить в канале #общий.";
        _authActionText.Text = register ? "Создать аккаунт" : "Войти";
        StyleAuthTab(_tabLogin, !register);
        StyleAuthTab(_tabRegister, register);
    }

    private static void StyleAuthTab(Button button, bool active)
    {
        button.Background = active ? UiTheme.S(UiTheme.Violet) : UiTheme.S(0, 0, 0, 0);
        button.Foreground = UiTheme.S(active ? Colors.White : UiTheme.Muted);
    }

    // ------------------------------------------------------------------ Каркас рабочего пространства

    private Grid BuildChatView()
    {
        _workspaceGrid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("68,236,*,304"),
            Background = UiTheme.S(UiTheme.Surface)
        };

        var rail = BuildRail();
        Grid.SetColumn(rail, 0);
        _workspaceGrid.Children.Add(rail);

        var sidebar = BuildSidebar();
        Grid.SetColumn(sidebar, 1);
        _workspaceGrid.Children.Add(sidebar);

        var main = BuildMainArea();
        Grid.SetColumn(main, 2);
        _workspaceGrid.Children.Add(main);

        var context = BuildContextPanel();
        Grid.SetColumn(context, 3);
        _workspaceGrid.Children.Add(context);

        RenderContext();
        return _workspaceGrid;
    }

    private Control BuildRail()
    {
        var rail = new Border
        {
            Background = UiTheme.S(UiTheme.Rail),
            BorderBrush = UiTheme.S(UiTheme.Stroke),
            BorderThickness = new Thickness(0, 0, 1, 0)
        };

        var stack = new StackPanel { Margin = new Thickness(0, 10, 0, 10) };

        var home = new Button
        {
            Width = 48,
            Height = 48,
            Margin = new Thickness(10, 0, 10, 4),
            Background = UiTheme.Accent(),
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(14),
            Content = LineIcon("M13 2 4 14h7l-1 8 9-12h-7l1-8Z", 22, UiTheme.S(Colors.White)),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            Cursor = new Cursor(StandardCursorType.Hand)
        };
        ToolTip.SetTip(home, "Личные сообщения и друзья");
        home.Click += (_, _) => ShowFriendsHome();
        _homeButton = home;
        stack.Children.Add(home);

        stack.Children.Add(new Border
        {
            Width = 32,
            Height = 1,
            Background = UiTheme.S(UiTheme.Stroke),
            Margin = new Thickness(18, 6, 18, 10)
        });

        _workspaceRailHost = new StackPanel();
        stack.Children.Add(_workspaceRailHost);

        var add = new Button
        {
            Width = 48,
            Height = 48,
            Margin = new Thickness(10, 4, 10, 0),
            Background = UiTheme.S(UiTheme.Panel),
            BorderBrush = UiTheme.S(UiTheme.Stroke),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(14),
            Content = LineIcon("M12 5v14M5 12h14", 19, UiTheme.S(UiTheme.Cyan)),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            Cursor = new Cursor(StandardCursorType.Hand)
        };
        ToolTip.SetTip(add, "Создать пространство");
        add.Click += async (_, _) => await ShowWorkspaceDialog(null);
        stack.Children.Add(add);

        rail.Child = stack;
        RebuildWorkspaceRail();
        return rail;
    }

    private void RebuildWorkspaceRail()
    {
        if (_workspaceRailHost is null) return;
        _workspaceRailHost.Children.Clear();
        foreach (var workspace in _vm.Workspaces)
            _workspaceRailHost.Children.Add(BuildWorkspaceRailButton(workspace));
    }

    private Control BuildWorkspaceRailButton(WorkspaceInfo workspace)
    {
        bool active = workspace.Id == _vm.CurrentWorkspace?.Id;
        var button = new Button
        {
            Width = 48,
            Height = 48,
            Margin = new Thickness(10, 4, 10, 4),
            Background = active ? UiTheme.Gradient(UiTheme.Violet, UiTheme.Blue) : UiTheme.S(UiTheme.Panel),
            BorderThickness = new Thickness(1),
            BorderBrush = UiTheme.S(active ? UiTheme.Cyan : UiTheme.Stroke),
            CornerRadius = new CornerRadius(14),
            Content = new TextBlock
            {
                Text = workspace.Initials,
                FontFamily = UiTheme.Font,
                FontSize = 13,
                FontWeight = FontWeight.Bold,
                Foreground = UiTheme.S(active ? Colors.White : UiTheme.Muted),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            },
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            Cursor = new Cursor(StandardCursorType.Hand)
        };
        ToolTip.SetTip(button, $"{workspace.Name} · {workspace.MemberCount} участн.");
        button.Click += (_, _) =>
        {
            _vm.SwitchWorkspace(workspace.Id);
            SetViewMode(false);
        };

        var menu = new ContextMenu();
        var settings = new MenuItem { Header = "Настройки пространства" };
        settings.Click += async (_, _) => await ShowWorkspaceDialog(workspace);
        menu.Items.Add(settings);
        var members = new MenuItem { Header = "Участники" };
        members.Click += async (_, _) => await ShowMembersDialog(workspace);
        menu.Items.Add(members);
        if (workspace.IsOwner)
        {
            menu.Items.Add(new Separator());
            var delete = new MenuItem { Header = "Удалить пространство" };
            delete.Click += async (_, _) => await DeleteWorkspaceAsync(workspace);
            menu.Items.Add(delete);
        }
        button.ContextMenu = menu;
        return button;
    }

    private Control BuildSidebar()
    {
        var sidebar = new Border
        {
            Background = UiTheme.S(UiTheme.Panel),
            BorderBrush = UiTheme.S(UiTheme.Stroke),
            BorderThickness = new Thickness(0, 0, 1, 0)
        };

        var grid = new Grid { RowDefinitions = new RowDefinitions("56,*,Auto") };

        var head = new Button
        {
            Height = 56,
            Background = UiTheme.S(0, 0, 0, 0),
            BorderThickness = new Thickness(0),
            Padding = new Thickness(16, 0),
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Center,
            Cursor = new Cursor(StandardCursorType.Hand)
        };
        var headRow = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        var headText = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        _serverTitle = new TextBlock
        {
            Text = _vm.CurrentWorkspaceName,
            FontFamily = UiTheme.Font,
            FontSize = 14,
            FontWeight = FontWeight.Bold,
            Foreground = UiTheme.S(UiTheme.Text)
        };
        headText.Children.Add(_serverTitle);
        _chatStatus = new TextBlock
        {
            Text = "Не подключено",
            FontFamily = UiTheme.Font,
            FontSize = 10,
            Foreground = UiTheme.S(UiTheme.Muted),
            Margin = new Thickness(0, 2, 0, 0),
            TextTrimming = TextTrimming.CharacterEllipsis
        };
        headText.Children.Add(_chatStatus);
        headRow.Children.Add(headText);
        headRow.Children.Add(LineIcon("m6 9 6 6 6-6", 14, UiTheme.S(UiTheme.Muted)));
        Grid.SetColumn(headRow.Children[1], 1);
        head.Content = headRow;

        var serverMenu = BuildServerMenu();
        FlyoutBase.SetAttachedFlyout(head, serverMenu);
        head.Click += (_, _) =>
        {
            if (_friendsMode || _dmMode)
            {
                SetViewMode(false);
                return;
            }
            FlyoutBase.SetAttachedFlyout(head, BuildServerMenu());
            FlyoutBase.ShowAttachedFlyout(head);
        };
        grid.Children.Add(head);

        _teamChannels = BuildTeamChannels();
        _personalSidebar = BuildPersonalSidebar();
        _sidebarHost = new ContentControl { Content = _teamChannels };
        Grid.SetRow(_sidebarHost, 1);
        grid.Children.Add(_sidebarHost);

        var userbar = BuildUserbar();
        Grid.SetRow(userbar, 2);
        grid.Children.Add(userbar);

        sidebar.Child = grid;
        return sidebar;
    }

    private Control BuildTeamChannels()
    {
        var channelScroll = new ScrollViewer
        {
            VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
            Padding = new Thickness(8, 8, 8, 8)
        };
        var channelStack = new StackPanel();

        var textHeader = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Margin = new Thickness(2, 2, 2, 6) };
        textHeader.Children.Add(SectionLabel("ТЕКСТОВЫЕ КАНАЛЫ"));
        var addChat = new Button
        {
            Width = 22,
            Height = 22,
            Background = UiTheme.S(0, 0, 0, 0),
            BorderThickness = new Thickness(0),
            Padding = new Thickness(0),
            Content = LineIcon("M12 5v14M5 12h14", 12, UiTheme.S(UiTheme.Muted)),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            Cursor = new Cursor(StandardCursorType.Hand)
        };
        ToolTip.SetTip(addChat, "Создать чат в пространстве");
        addChat.Click += async (_, _) => await ShowChatDialog(null);
        Grid.SetColumn(addChat, 1);
        textHeader.Children.Add(addChat);
        channelStack.Children.Add(textHeader);

        var channelList = new ItemsControl
        {
            ItemsSource = _vm.Channels,
            ItemTemplate = new FuncDataTemplate<ChannelInfo>((channel, _) => BuildChannelRow(channel), false)
        };
        channelStack.Children.Add(channelList);

        channelScroll.Content = channelStack;
        return channelScroll;
    }

    /// <summary>
    /// Боковая панель личных сообщений: вход в «Друзья», список диалогов
    /// с конкретными людьми и компактный список коллег в сети.
    /// </summary>
    private Control BuildPersonalSidebar()
    {
        var scroll = new ScrollViewer
        {
            VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
            Padding = new Thickness(8, 10, 8, 10)
        };
        var stack = new StackPanel();

        _personalSearch = new TextBox
        {
            Watermark = "Найти или начать беседу",
            Height = 36,
            FontFamily = UiTheme.Font,
            FontSize = 11.5,
            Background = UiTheme.S(UiTheme.Rail),
            BorderBrush = UiTheme.S(UiTheme.Stroke),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(10, 0),
            Foreground = UiTheme.S(UiTheme.Text),
            CaretBrush = UiTheme.S(UiTheme.Violet),
            SelectionBrush = UiTheme.S(UiTheme.Violet, 110),
            Margin = new Thickness(0, 0, 0, 10)
        };
        _personalSearch.TextChanged += (_, _) => RefreshPersonalSidebar();
        stack.Children.Add(_personalSearch);

        var friendsEntry = new Button
        {
            Height = 54,
            Padding = new Thickness(8, 0),
            Background = UiTheme.S(UiTheme.Selection),
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(9),
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Center,
            Cursor = new Cursor(StandardCursorType.Hand)
        };
        var entryGrid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };
        entryGrid.Children.Add(new Border
        {
            Width = 32,
            Height = 32,
            CornerRadius = new CornerRadius(10),
            Background = UiTheme.S(UiTheme.Panel),
            Child = new TextBlock
            {
                Text = "◎",
                FontFamily = UiTheme.Font,
                FontSize = 16,
                Foreground = UiTheme.S(UiTheme.Cyan),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }
        });
        var entryText = new StackPanel { Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        entryText.Children.Add(new TextBlock
        {
            Text = "Друзья",
            FontFamily = UiTheme.Font,
            FontSize = 12.5,
            FontWeight = FontWeight.SemiBold,
            Foreground = UiTheme.S(UiTheme.Text)
        });
        entryText.Children.Add(new TextBlock
        {
            Text = "Все люди и личные диалоги",
            FontFamily = UiTheme.Font,
            FontSize = 9.5,
            Foreground = UiTheme.S(UiTheme.Muted),
            Margin = new Thickness(0, 2, 0, 0),
            TextTrimming = TextTrimming.CharacterEllipsis
        });
        Grid.SetColumn(entryText, 1);
        entryGrid.Children.Add(entryText);
        entryGrid.Children.Add(LineIcon("m9 6 6 6-6 6", 14, UiTheme.S(UiTheme.Faint)));
        Grid.SetColumn(entryGrid.Children[2], 2);
        friendsEntry.Content = entryGrid;
        friendsEntry.Click += (_, _) => ShowFriendsHome();
        stack.Children.Add(friendsEntry);

        var chatsHeader = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Margin = new Thickness(4, 16, 4, 6) };
        chatsHeader.Children.Add(SectionLabel("ЛИЧНЫЕ СООБЩЕНИЯ"));
        var addChat = new Button
        {
            Width = 22,
            Height = 22,
            Background = UiTheme.S(0, 0, 0, 0),
            BorderThickness = new Thickness(0),
            Padding = new Thickness(0),
            Content = LineIcon("M12 5v14M5 12h14", 12, UiTheme.S(UiTheme.Muted)),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            Cursor = new Cursor(StandardCursorType.Hand)
        };
        ToolTip.SetTip(addChat, "Начать личный диалог");
        addChat.Click += (_, _) => ShowFriendsHome();
        Grid.SetColumn(addChat, 1);
        chatsHeader.Children.Add(addChat);
        stack.Children.Add(chatsHeader);

        _personalChatsHost = new StackPanel();
        stack.Children.Add(_personalChatsHost);

        var friendsHeader = new Grid { Margin = new Thickness(4, 16, 4, 6) };
        friendsHeader.Children.Add(SectionLabel("В СЕТИ"));
        stack.Children.Add(friendsHeader);

        _personalFriendsHost = new StackPanel();
        stack.Children.Add(_personalFriendsHost);

        var back = SecondaryButton("К каналам пространства", 32);
        back.Margin = new Thickness(2, 16, 2, 0);
        back.HorizontalAlignment = HorizontalAlignment.Stretch;
        back.Click += (_, _) => SetViewMode(false);
        stack.Children.Add(back);

        scroll.Content = stack;
        RefreshPersonalSidebar();
        return scroll;
    }

    private void RefreshPersonalSidebar()
    {
        if (_personalChatsHost is null || _personalFriendsHost is null) return;

        _personalChatsHost.Children.Clear();
        _personalFriendsHost.Children.Clear();

        string filter = _personalSearch?.Text?.Trim() ?? "";
        bool Matches(string text) => filter.Length == 0 ||
            text.Contains(filter, StringComparison.OrdinalIgnoreCase);

        var conversations = _vm.DmConversations
            .Where(item => Matches(item.DisplayName) || Matches(item.PeerUsername) || Matches(item.LastPreview))
            .ToList();
        if (conversations.Count == 0)
        {
            _personalChatsHost.Children.Add(PersonalSidebarHint(filter.Length == 0
                ? "Пока нет личных диалогов. Выберите человека ниже и напишите первым."
                : $"По запросу «{filter}» диалогов не найдено."));
        }
        else
        {
            foreach (var conversation in conversations)
                _personalChatsHost.Children.Add(DmSidebarRow(conversation));
        }

        var online = _vm.OnlineUsers
            .Where(user => !user.IsSelf && !user.IsOffline &&
                (Matches(string.IsNullOrWhiteSpace(user.Name) ? user.Username : user.Name) ||
                 Matches(user.Username)))
            .ToList();
        if (online.Count == 0)
        {
            _personalFriendsHost.Children.Add(PersonalSidebarHint(filter.Length == 0
                ? "Сейчас никого нет в сети."
                : $"По запросу «{filter}» никого не найдено."));
        }
        else
        {
            foreach (var user in online.Take(8))
            {
                var captured = user;
                _personalFriendsHost.Children.Add(PersonalFriendRow(captured));
            }

            if (online.Count > 8)
            {
                var all = PersonalSidebarRow(
                    "…",
                    "Все друзья",
                    $"{online.Count} человек в сети",
                    ShowFriendsHome,
                    UiTheme.Faint);
                _personalFriendsHost.Children.Add(all);
            }
        }
    }

    /// <summary>Строка личного диалога: аватар, имя, последнее сообщение и непрочитанные.</summary>
    private Control DmSidebarRow(DmConversation conversation)
    {
        bool active = _dmMode && _vm.CurrentDm is not null &&
                      (_vm.CurrentDm.Id == conversation.Id ||
                       _vm.CurrentDm.PeerUsername.Equals(conversation.PeerUsername, StringComparison.OrdinalIgnoreCase));

        var row = new Button
        {
            Height = 52,
            Padding = new Thickness(6, 0),
            Margin = new Thickness(0, 1),
            Background = active ? UiTheme.S(UiTheme.Selection) : UiTheme.S(0, 0, 0, 0),
            BorderBrush = active ? UiTheme.S(UiTheme.Cyan) : UiTheme.S(0, 0, 0, 0),
            BorderThickness = new Thickness(active ? 3 : 0, 0, 0, 0),
            CornerRadius = new CornerRadius(7),
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Center,
            Cursor = new Cursor(StandardCursorType.Hand)
        };
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };
        grid.Children.Add(UiTheme.Avatar(conversation.DisplayName, 30));

        var info = new StackPanel { Margin = new Thickness(9, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        info.Children.Add(new TextBlock
        {
            Text = conversation.DisplayName,
            FontFamily = UiTheme.Font,
            FontSize = 11.5,
            FontWeight = FontWeight.SemiBold,
            Foreground = UiTheme.S(UiTheme.Text),
            TextTrimming = TextTrimming.CharacterEllipsis
        });
        info.Children.Add(new TextBlock
        {
            Text = conversation.LastPreview,
            FontFamily = UiTheme.Font,
            FontSize = 9,
            Foreground = UiTheme.S(conversation.HasUnread ? UiTheme.Muted : UiTheme.Faint),
            TextTrimming = TextTrimming.CharacterEllipsis,
            Margin = new Thickness(0, 1, 0, 0)
        });
        Grid.SetColumn(info, 1);
        grid.Children.Add(info);

        var meta = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right };
        meta.Children.Add(new TextBlock
        {
            Text = conversation.TimeLabel,
            FontFamily = UiTheme.Font,
            FontSize = 8.5,
            Foreground = UiTheme.S(UiTheme.Faint),
            HorizontalAlignment = HorizontalAlignment.Right
        });
        if (conversation.HasUnread)
        {
            meta.Children.Add(new Border
            {
                Background = UiTheme.S(UiTheme.Cyan),
                CornerRadius = new CornerRadius(999),
                Padding = new Thickness(5, 1),
                Margin = new Thickness(0, 3, 0, 0),
                HorizontalAlignment = HorizontalAlignment.Right,
                Child = new TextBlock
                {
                    Text = conversation.Unread > 99 ? "99+" : conversation.Unread.ToString(),
                    FontFamily = UiTheme.Font,
                    FontSize = 8.5,
                    FontWeight = FontWeight.Bold,
                    Foreground = UiTheme.S(UiTheme.Rail)
                }
            });
        }
        else
        {
            var dot = PresenceDot(conversation.PeerPresence, conversation.PeerIsOnline, conversation.PresenceLabel, 8);
            dot.HorizontalAlignment = HorizontalAlignment.Right;
            dot.Margin = new Thickness(0, 2, 0, 0);
            meta.Children.Add(dot);
        }
        Grid.SetColumn(meta, 2);
        meta.Margin = new Thickness(8, 0, 2, 0);
        grid.Children.Add(meta);

        row.Content = grid;
        string conversationId = conversation.Id;
        row.Click += (_, _) =>
        {
            _vm.OpenDmById(conversationId);
            SetMainView(MainView.Direct);
        };
        row.PointerEntered += (_, _) => { if (!active) row.Background = UiTheme.S(UiTheme.SurfaceLight); };
        row.PointerExited += (_, _) => { if (!active) row.Background = UiTheme.S(0, 0, 0, 0); };
        return row;
    }

    private static Control PersonalSidebarHint(string text) => new Border
    {
        Background = UiTheme.S(UiTheme.Rail),
        CornerRadius = new CornerRadius(8),
        Padding = new Thickness(10, 10),
        Margin = new Thickness(0, 2, 0, 0),
        Child = new TextBlock
        {
            Text = text,
            FontFamily = UiTheme.Font,
            FontSize = 10,
            LineHeight = 15,
            TextWrapping = TextWrapping.Wrap,
            Foreground = UiTheme.S(UiTheme.Muted)
        }
    };

    private Control PersonalSidebarRow(string glyph, string title, string subtitle, Action click, Color color)
    {
        var row = new Button
        {
            Height = 44,
            Padding = new Thickness(6, 0),
            Margin = new Thickness(0, 1),
            Background = UiTheme.S(0, 0, 0, 0),
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(7),
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Center,
            Cursor = new Cursor(StandardCursorType.Hand)
        };
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
        grid.Children.Add(new TextBlock
        {
            Text = glyph,
            FontFamily = UiTheme.Font,
            FontSize = 15,
            FontWeight = FontWeight.SemiBold,
            Foreground = UiTheme.S(color),
            Width = 24,
            TextAlignment = TextAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        });
        var info = new StackPanel { Margin = new Thickness(6, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        info.Children.Add(new TextBlock
        {
            Text = title,
            FontFamily = UiTheme.Font,
            FontSize = 11.5,
            FontWeight = FontWeight.SemiBold,
            Foreground = UiTheme.S(UiTheme.Text),
            TextTrimming = TextTrimming.CharacterEllipsis
        });
        info.Children.Add(new TextBlock
        {
            Text = subtitle,
            FontFamily = UiTheme.Font,
            FontSize = 9,
            Foreground = UiTheme.S(UiTheme.Muted),
            TextTrimming = TextTrimming.CharacterEllipsis,
            Margin = new Thickness(0, 1, 0, 0)
        });
        Grid.SetColumn(info, 1);
        grid.Children.Add(info);
        row.Content = grid;
        row.Click += (_, _) => click();
        row.PointerEntered += (_, _) => row.Background = UiTheme.S(UiTheme.SurfaceLight);
        row.PointerExited += (_, _) => row.Background = UiTheme.S(0, 0, 0, 0);
        return row;
    }

    private Control PersonalFriendRow(OnlineUser user)
    {
        string display = string.IsNullOrWhiteSpace(user.Name) ? user.Username : user.Name;
        var row = new Button
        {
            Height = 42,
            Padding = new Thickness(6, 0),
            Margin = new Thickness(0, 1),
            Background = UiTheme.S(0, 0, 0, 0),
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(7),
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Center,
            Cursor = new Cursor(StandardCursorType.Hand)
        };
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };
        grid.Children.Add(UiTheme.Avatar(display, 28));
        var info = new StackPanel { Margin = new Thickness(9, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        info.Children.Add(new TextBlock
        {
            Text = display,
            FontFamily = UiTheme.Font,
            FontSize = 11.5,
            FontWeight = FontWeight.SemiBold,
            Foreground = UiTheme.S(UiTheme.Text),
            TextTrimming = TextTrimming.CharacterEllipsis
        });
        info.Children.Add(new TextBlock
        {
            Text = user.PresenceLabel,
            FontFamily = UiTheme.Font,
            FontSize = 9,
            Foreground = UiTheme.S(UiTheme.Muted)
        });
        Grid.SetColumn(info, 1);
        grid.Children.Add(info);
        var dot = PresenceDot(user.Presence, user.PresenceLabel, 9);
        Grid.SetColumn(dot, 2);
        grid.Children.Add(dot);
        row.Content = grid;
        row.Click += (_, _) => OpenUserProfile(user.Username);
        row.PointerEntered += (_, _) => row.Background = UiTheme.S(UiTheme.SurfaceLight);
        row.PointerExited += (_, _) => row.Background = UiTheme.S(0, 0, 0, 0);
        return row;
    }

    /// <summary>Меню пространства: управление чатами, участниками и настройками.</summary>
    private MenuFlyout BuildServerMenu()
    {
        var menu = new MenuFlyout();
        var workspace = _vm.CurrentWorkspace;

        menu.Items.Add(ServerMenuItem("Создать чат", async () => await ShowChatDialog(null)));
        menu.Items.Add(ServerMenuItem("Участники пространства", async () => await ShowMembersDialog(workspace)));

        var invite = ServerMenuItem("Пригласить людей", async () =>
        {
            if (workspace is null) return;
            var top = TopLevel.GetTopLevel(this);
            string info = $"Пространство «{workspace.Name}» (ID: {workspace.Id}) · сервер {_vm.Endpoint}";
            if (top?.Clipboard is not null) await top.Clipboard.SetTextAsync(info);
            Toast("Данные пространства скопированы — отправьте коллеге");
        });
        menu.Items.Add(invite);

        menu.Items.Add(new Separator());
        if (workspace is not null && workspace.IsOwner)
        {
            menu.Items.Add(ServerMenuItem("Настройки пространства", async () => await ShowWorkspaceDialog(workspace)));
            menu.Items.Add(ServerMenuItem("Удалить пространство", async () => await DeleteWorkspaceAsync(workspace)));
            menu.Items.Add(new Separator());
        }

        menu.Items.Add(ServerMenuItem("Создать пространство", async () => await ShowWorkspaceDialog(null)));
        menu.Items.Add(ServerMenuItem("Настройки уведомлений", () => OpenUserSettings("notifications")));
        menu.Items.Add(ServerMenuItem("Настройки конфиденциальности", () => OpenUserSettings("privacy")));
        menu.Items.Add(ServerMenuItem("Изменить профиль", () =>
        {
            if (_vm.IsAuthenticated) OpenUserSettings("profile");
        }));
        menu.Items.Add(ServerMenuItem("Копировать информацию о сервере", async () =>
        {
            string info = $"{workspace?.Name ?? _serverData.Name} · {_vm.Endpoint}";
            var top = TopLevel.GetTopLevel(this);
            if (top?.Clipboard is not null) await top.Clipboard.SetTextAsync(info);
            Toast("Информация скопирована");
        }));
        return menu;
    }

    private static MenuItem ServerMenuItem(string header, Action click)
    {
        var item = new MenuItem { Header = header };
        item.Click += (_, _) => click();
        return item;
    }

    private static TextBlock SectionLabel(string text) => new()
    {
        Text = text,
        FontFamily = UiTheme.Font,
        FontSize = 9,
        FontWeight = FontWeight.SemiBold,
        Foreground = UiTheme.S(UiTheme.Faint),
        VerticalAlignment = VerticalAlignment.Center
    };

    private Control BuildChannelRow(ChannelInfo channel)
    {
        var row = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
        row.Children.Add(new TextBlock
        {
            Text = "#",
            FontFamily = UiTheme.Font,
            FontSize = 16,
            FontWeight = FontWeight.SemiBold,
            Foreground = UiTheme.S(UiTheme.Faint),
            Margin = new Thickness(2, 0, 8, 0),
            VerticalAlignment = VerticalAlignment.Center
        });
        row.Children.Add(new TextBlock
        {
            Text = channel.Name,
            FontFamily = UiTheme.Font,
            FontSize = 12.5,
            Foreground = UiTheme.S(UiTheme.Muted),
            TextTrimming = TextTrimming.CharacterEllipsis,
            VerticalAlignment = VerticalAlignment.Center
        });
        Grid.SetColumn(row.Children[1], 1);

        var button = new Button
        {
            Content = row,
            Height = 32,
            Padding = new Thickness(8, 0),
            Margin = new Thickness(0, 0, 0, 1),
            Background = UiTheme.S(0, 0, 0, 0),
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(6),
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Center,
            Cursor = new Cursor(StandardCursorType.Hand)
        };
        ToolTip.SetTip(button, string.IsNullOrWhiteSpace(channel.Description)
            ? $"Перейти в #{channel.Name}"
            : channel.Description);
        button.Click += (_, _) =>
        {
            _vm.JoinChannel(channel.Name);
            SetViewMode(false);
        };
        var menu = new ContextMenu();
        var edit = new MenuItem { Header = "Изменить чат" };
        edit.Click += async (_, _) => await ShowChatDialog(channel);
        menu.Items.Add(edit);
        if (!channel.IsNotifications)
        {
            var remove = new MenuItem { Header = "Удалить чат" };
            remove.Click += async (_, _) => await DeleteChatAsync(channel);
            menu.Items.Add(remove);
        }
        button.ContextMenu = menu;
        button.PointerEntered += (_, _) =>
        {
            if (!channel.Name.Equals(_vm.CurrentChannel, StringComparison.OrdinalIgnoreCase))
                button.Background = UiTheme.S(UiTheme.SurfaceLight);
        };
        button.PointerExited += (_, _) =>
        {
            if (!channel.Name.Equals(_vm.CurrentChannel, StringComparison.OrdinalIgnoreCase))
                button.Background = UiTheme.S(0, 0, 0, 0);
        };
        _channelButtons[channel.Name] = button;
        return button;
    }

    private Control BuildUserbar()
    {
        var bar = new Border
        {
            Background = UiTheme.S(UiTheme.Rail),
            BorderBrush = UiTheme.S(UiTheme.Stroke),
            BorderThickness = new Thickness(0, 1, 0, 0),
            Padding = new Thickness(8, 7)
        };
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };

        var profile = new Button
        {
            Background = UiTheme.S(0, 0, 0, 0),
            BorderThickness = new Thickness(0),
            Padding = new Thickness(2),
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Center,
            Cursor = new Cursor(StandardCursorType.Hand)
        };
        var info = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };
        var avatarGrid = new Grid { Width = 34, Height = 34 };
        _meAvatarHost = new ContentControl
        {
            Content = UiTheme.Avatar("?", 32),
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        avatarGrid.Children.Add(_meAvatarHost);
        _statusDot = new TextBlock
        {
            Text = "●",
            FontFamily = UiTheme.Font,
            FontSize = 11,
            Foreground = UiTheme.S(UiTheme.Cyan),
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0, 0, -1, -1)
        };
        avatarGrid.Children.Add(_statusDot);
        info.Children.Add(avatarGrid);

        var nameStack = new StackPanel { Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        _currentUserName = new TextBlock
        {
            FontFamily = UiTheme.Font,
            FontSize = 11.5,
            FontWeight = FontWeight.SemiBold,
            Foreground = UiTheme.S(UiTheme.Text),
            TextTrimming = TextTrimming.CharacterEllipsis
        };
        _currentUserRole = new TextBlock
        {
            FontFamily = UiTheme.Font,
            FontSize = 9.5,
            Foreground = UiTheme.S(UiTheme.Muted),
            Margin = new Thickness(0, 1, 0, 0),
            TextTrimming = TextTrimming.CharacterEllipsis
        };
        nameStack.Children.Add(_currentUserName);
        nameStack.Children.Add(_currentUserRole);
        info.Children.Add(nameStack);
        Grid.SetColumn(nameStack, 1);

        var selfTag = new TextBlock
        {
            Text = "ВЫ",
            FontFamily = UiTheme.Font,
            FontSize = 8,
            FontWeight = FontWeight.Bold,
            Foreground = UiTheme.S(UiTheme.Violet),
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(4, 0, 0, 0)
        };
        Grid.SetColumn(selfTag, 2);
        info.Children.Add(selfTag);

        profile.Content = info;
        profile.Click += (_, _) => OpenMyProfile();
        grid.Children.Add(profile);

        var actions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        var settings = MiniIconButton("M12 15.5a3.5 3.5 0 1 0 0-7 3.5 3.5 0 0 0 0 7ZM19.4 15a1.7 1.7 0 0 0 .34 1.88l.06.06a2 2 0 1 1-2.83 2.83l-.06-.06a1.7 1.7 0 0 0-1.88-.34 1.7 1.7 0 0 0-1.03 1.56V21a2 2 0 1 1-4 0v-.1a1.7 1.7 0 0 0-1.03-1.56 1.7 1.7 0 0 0-1.88.34l-.06.06a2 2 0 1 1-2.83-2.83l.06-.06A1.7 1.7 0 0 0 4.6 15a1.7 1.7 0 0 0-1.56-1.03H3a2 2 0 1 1 0-4h.1a1.7 1.7 0 0 0 1.56-1.1 1.7 1.7 0 0 0-.34-1.88l-.06-.06a2 2 0 1 1 2.83-2.83l.06.06A1.7 1.7 0 0 0 9 4.6a1.7 1.7 0 0 0 1.03-1.56V3a2 2 0 1 1 4 0v.1A1.7 1.7 0 0 0 15 4.6a1.7 1.7 0 0 0 1.88-.34l.06-.06a2 2 0 1 1 2.83 2.83l-.06.06A1.7 1.7 0 0 0 19.4 9c.14.63.7 1.1 1.36 1.1H21a2 2 0 1 1 0 4h-.1a1.7 1.7 0 0 0-1.5.9Z", "Настройки пользователя");
        settings.Click += (_, _) => OpenUserSettings("account");
        actions.Children.Add(settings);

        var logout = MiniIconButton("M10 17l5-5-5-5M15 12H3M21 12a9 9 0 0 1-9 9", "Выйти из аккаунта");
        logout.Click += async (_, _) => await LogoutAsync();
        actions.Children.Add(logout);

        Grid.SetColumn(actions, 1);
        grid.Children.Add(actions);
        bar.Child = grid;
        return bar;
    }

    // ------------------------------------------------------------------ Центральная область

    private Control BuildMainArea()
    {
        var main = new Grid
        {
            RowDefinitions = new RowDefinitions("58,*"),
            Background = UiTheme.S(UiTheme.Main)
        };

        _mainArea = main;
        _mainHeader = BuildHeader();
        main.Children.Add(_mainHeader);

        var content = new Grid();
        _chatPanel = BuildChatPanel();
        _tasksPanel = BuildTasksPanel();
        _tasksPanel.IsVisible = false;
        _friendsPanel = BuildFriendsPanel();
        _friendsPanel.IsVisible = false;
        _dmPanel = BuildDmPanel();
        _dmPanel.IsVisible = false;
        content.Children.Add(_chatPanel);
        content.Children.Add(_tasksPanel);
        content.Children.Add(_friendsPanel);
        content.Children.Add(_dmPanel);
        Grid.SetRow(content, 1);
        main.Children.Add(content);

        return main;
    }

    private Control BuildHeader()
    {
        var header = new Border
        {
            Background = UiTheme.S(UiTheme.Main),
            BorderBrush = UiTheme.S(UiTheme.Stroke),
            BorderThickness = new Thickness(0, 0, 0, 1),
            Padding = new Thickness(18, 0, 14, 0)
        };

        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };

        var title = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
        _channelGlyph = new TextBlock
        {
            Text = "#",
            FontFamily = UiTheme.Font,
            FontSize = 20,
            FontWeight = FontWeight.Bold,
            Foreground = UiTheme.S(UiTheme.Violet),
            Margin = new Thickness(0, 0, 9, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
        title.Children.Add(_channelGlyph);

        var titleStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        _channelTitle = new TextBlock
        {
            Text = "общий",
            FontFamily = UiTheme.Font,
            FontSize = 14.5,
            FontWeight = FontWeight.Bold,
            Foreground = UiTheme.S(UiTheme.Text)
        };
        _channelTopic = new TextBlock
        {
            Text = "Общаемся, делимся новостями и помогаем друг другу",
            FontFamily = UiTheme.Font,
            FontSize = 10.5,
            Foreground = UiTheme.S(UiTheme.Muted),
            TextTrimming = TextTrimming.CharacterEllipsis,
            MaxWidth = 370,
            Margin = new Thickness(0, 1, 0, 0)
        };
        titleStack.Children.Add(_channelTitle);
        titleStack.Children.Add(_channelTopic);
        Grid.SetColumn(titleStack, 1);
        title.Children.Add(titleStack);
        grid.Children.Add(title);

        var actions = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center
        };

        var tabsBorder = new Border
        {
            Background = UiTheme.S(UiTheme.Rail),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(2),
            Margin = new Thickness(0, 0, 10, 0)
        };
        var tabs = new StackPanel { Orientation = Orientation.Horizontal };
        _tabTasks = ViewTabButton(TabContent("Скрам", out _taskBadge));
        _tabTasks.Click += (_, _) => SetViewMode(true);
        tabs.Children.Add(_tabTasks);
        tabsBorder.Child = tabs;
        actions.Children.Add(tabsBorder);
        StyleViewTab(_tabTasks, false);

        var onlinePill = new Border
        {
            CornerRadius = new CornerRadius(999),
            Background = UiTheme.S(UiTheme.Rail),
            Padding = new Thickness(10, 6),
            Margin = new Thickness(0, 0, 8, 0)
        };
        var pill = new StackPanel { Orientation = Orientation.Horizontal };
        pill.Children.Add(new TextBlock
        {
            Text = "●",
            FontFamily = UiTheme.Font,
            FontSize = 10,
            Foreground = UiTheme.S(UiTheme.Cyan),
            VerticalAlignment = VerticalAlignment.Center
        });
        _onlineCount = new TextBlock
        {
            Text = "0 онлайн",
            FontFamily = UiTheme.Font,
            FontSize = 10.5,
            Foreground = UiTheme.S(UiTheme.Text),
            Margin = new Thickness(6, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
        pill.Children.Add(_onlineCount);
        onlinePill.Child = pill;
        actions.Children.Add(onlinePill);

        var help = IconButton("M9.1 9a3 3 0 0 1 5.8 1c0 2-3 3-3 3M12 17h.01", 16, "Справка команд");
        help.Margin = new Thickness(0, 0, 6, 0);
        help.Click += (_, _) => OpenCommandHelp();
        actions.Children.Add(help);

        var settings = IconButton(
            "M12 15.5a3.5 3.5 0 1 0 0-7 3.5 3.5 0 0 0 0 7ZM19.4 15a1.7 1.7 0 0 0 .34 1.88l.06.06a2 2 0 1 1-2.83 2.83l-.06-.06a1.7 1.7 0 0 0-1.88-.34 1.7 1.7 0 0 0-1.03 1.56V21a2 2 0 1 1-4 0v-.1a1.7 1.7 0 0 0-1.03-1.56 1.7 1.7 0 0 0-1.88.34l-.06.06a2 2 0 1 1-2.83-2.83l.06-.06A1.7 1.7 0 0 0 4.6 15a1.7 1.7 0 0 0-1.56-1.03H3a2 2 0 1 1 0-4h.1a1.7 1.7 0 0 0 1.56-1.1 1.7 1.7 0 0 0-.34-1.88l-.06-.06a2 2 0 1 1 2.83-2.83l.06.06A1.7 1.7 0 0 0 9 4.6a1.7 1.7 0 0 0 1.03-1.56V3a2 2 0 1 1 4 0v.1A1.7 1.7 0 0 0 15 4.6a1.7 1.7 0 0 0 1.88-.34l.06-.06a2 2 0 1 1 2.83 2.83l-.06.06A1.7 1.7 0 0 0 19.4 9c.14.63.7 1.1 1.36 1.1H21a2 2 0 1 1 0 4h-.1a1.7 1.7 0 0 0-1.5.9Z",
            16,
            "Настройки пользователя");
        settings.Margin = new Thickness(0, 0, 6, 0);
        settings.Click += (_, _) => OpenUserSettings("account");
        actions.Children.Add(settings);

        var members = IconButton(
            "M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2M9 11a4 4 0 1 0 0-8 4 4 0 0 0 0 8ZM22 21v-2a4 4 0 0 0-3-3.9",
            16,
            "Показать/скрыть контекст");
        members.Click += (_, _) =>
        {
            _membersVisible = !_membersVisible;
            _contextPanel.IsVisible = _membersVisible;
            _workspaceGrid.ColumnDefinitions[3].Width = _membersVisible ? new GridLength(304) : new GridLength(0);
        };
        actions.Children.Add(members);

        Grid.SetColumn(actions, 1);
        grid.Children.Add(actions);
        header.Child = grid;
        return header;
    }

    private ContentControl TabContent(string text, out TextBlock badge)
    {
        badge = new TextBlock
        {
            Text = "0",
            FontFamily = UiTheme.Font,
            FontSize = 9,
            FontWeight = FontWeight.Bold,
            Foreground = UiTheme.S(UiTheme.Rail),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

        var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        row.Children.Add(new TextBlock
        {
            Text = text,
            FontFamily = UiTheme.Font,
            FontSize = 11.5,
            FontWeight = FontWeight.SemiBold,
            Foreground = UiTheme.S(UiTheme.Text),
            VerticalAlignment = VerticalAlignment.Center
        });

        var badgeBorder = new Border
        {
            Background = UiTheme.S(UiTheme.Yellow),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(5, 1),
            Margin = new Thickness(7, 0, 0, 0),
            Child = badge
        };
        row.Children.Add(badgeBorder);
        return new ContentControl { Content = row };
    }

    private static Button ViewTabButton(ContentControl content) => new()
    {
        Content = content,
        Height = 30,
        Padding = new Thickness(12, 0),
        Background = UiTheme.S(0, 0, 0, 0),
        BorderThickness = new Thickness(0),
        CornerRadius = new CornerRadius(6),
        HorizontalContentAlignment = HorizontalAlignment.Center,
        VerticalContentAlignment = VerticalAlignment.Center,
        Cursor = new Cursor(StandardCursorType.Hand)
    };

    private static void StyleViewTab(Button button, bool active)
    {
        button.Background = active ? UiTheme.S(UiTheme.Selection) : UiTheme.S(0, 0, 0, 0);
        if (button.Content is ContentControl { Content: StackPanel row } &&
            row.Children.Count > 0 && row.Children[0] is TextBlock label)
        {
            label.Foreground = UiTheme.S(active ? UiTheme.Text : UiTheme.Muted);
        }
    }

    private Control BuildContextPanel()
    {
        _contextPanel = new Border
        {
            Background = UiTheme.S(UiTheme.Panel),
            BorderBrush = UiTheme.S(UiTheme.Stroke),
            BorderThickness = new Thickness(1, 0, 0, 0)
        };

        _contextHost = new ContentControl();
        var scroll = new ScrollViewer
        {
            Content = _contextHost,
            VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled
        };
        _contextPanel.Child = scroll;
        return _contextPanel;
    }

    private Control BuildChatPanel()
    {
        var grid = new Grid { RowDefinitions = new RowDefinitions("*,Auto") };
        grid.Children.Add(BuildMessagesArea());

        var composer = BuildComposer();
        Grid.SetRow(composer, 1);
        grid.Children.Add(composer);
        return grid;
    }

    private Control BuildMessagesArea()
    {
        var area = new Grid
        {
            RowDefinitions = new RowDefinitions("Auto,*")
        };

        area.Children.Add(new Border
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            CornerRadius = new CornerRadius(999),
            Background = UiTheme.S(UiTheme.Rail),
            Padding = new Thickness(12, 4),
            Margin = new Thickness(0, 12, 0, 4),
            Child = new TextBlock
            {
                Text = "СЕГОДНЯ",
                FontFamily = UiTheme.Font,
                FontSize = 8.5,
                FontWeight = FontWeight.SemiBold,
                Foreground = UiTheme.S(UiTheme.Faint)
            }
        });

        _messagesScroll = new ScrollViewer
        {
            VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled
        };
        _messagesScroll.ScrollChanged += (_, _) => OnMessagesScrollChanged();

        _messageFeed = new ItemsControl
        {
            ItemsSource = _vm.Messages,
            ItemTemplate = new FuncDataTemplate<ChatMessage>((message, _) => BuildMessageView(message), false),
            MaxWidth = 1000,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(12, 4, 12, 14)
        };

        _messagesScroll.Content = _messageFeed;
        Grid.SetRow(_messagesScroll, 1);
        area.Children.Add(_messagesScroll);

        _emptyChatHint = new TextBlock
        {
            Text = "Напишите первое сообщение в #общий.",
            FontFamily = UiTheme.Font,
            FontSize = 11.5,
            LineHeight = 17,
            Foreground = UiTheme.S(UiTheme.Muted),
            TextWrapping = TextWrapping.Wrap,
            TextAlignment = TextAlignment.Center,
            Margin = new Thickness(0, 7, 0, 0)
        };

        var emptyStack = new StackPanel
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            MaxWidth = 360
        };
        emptyStack.Children.Add(new Border
        {
            Width = 62,
            Height = 62,
            CornerRadius = new CornerRadius(20),
            Background = UiTheme.S(UiTheme.Yellow, 30),
            BorderBrush = UiTheme.S(UiTheme.Yellow, 70),
            BorderThickness = new Thickness(1),
            HorizontalAlignment = HorizontalAlignment.Center,
            Child = LineIcon("M21 15a4 4 0 0 1-4 4H8l-5 3V7a4 4 0 0 1 4-4h10a4 4 0 0 1 4 4Z", 28, UiTheme.S(UiTheme.Yellow))
        });
        emptyStack.Children.Add(new TextBlock
        {
            Text = "Здесь пока тихо",
            FontFamily = UiTheme.Font,
            FontSize = 17,
            FontWeight = FontWeight.Bold,
            Foreground = UiTheme.S(UiTheme.Text),
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 14, 0, 0)
        });
        emptyStack.Children.Add(new TextBlock
        {
            Text = "Начните разговор с командой — сообщения сразу появятся у всех участников.",
            FontFamily = UiTheme.Font,
            FontSize = 11,
            LineHeight = 17,
            Foreground = UiTheme.S(UiTheme.Muted),
            TextWrapping = TextWrapping.Wrap,
            TextAlignment = TextAlignment.Center,
            Margin = new Thickness(0, 7, 0, 0)
        });
        emptyStack.Children.Add(_emptyChatHint);

        _emptyChatState = new Border
        {
            IsVisible = false,
            Padding = new Thickness(24),
            Child = emptyStack
        };
        Grid.SetRow(_emptyChatState, 1);
        area.Children.Add(_emptyChatState);

        _jumpToBottomButton = new Button
        {
            Content = "↓  Вниз",
            Width = 88,
            Height = 30,
            FontFamily = UiTheme.Font,
            FontSize = 10.5,
            Foreground = UiTheme.S(Colors.White),
            Background = UiTheme.S(UiTheme.Violet),
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(15),
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0, 0, 18, 12),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            Cursor = new Cursor(StandardCursorType.Hand),
            IsVisible = false
        };
        _jumpToBottomButton.SetValue(Panel.ZIndexProperty, 5);
        _jumpToBottomButton.Click += (_, _) => JumpToBottom();
        Grid.SetRow(_jumpToBottomButton, 1);
        area.Children.Add(_jumpToBottomButton);

        return area;
    }

    private Control BuildMessageView(ChatMessage message)
    {
        if (message.Kind != MessageKind.Chat)
        {
            var color = message.Kind == MessageKind.Error ? UiTheme.Error
                : message.Kind == MessageKind.Hint ? UiTheme.Info
                : UiTheme.Muted;
            return new Border
            {
                Background = message.Kind == MessageKind.Error ? UiTheme.S(UiTheme.Error, 60) : UiTheme.S(UiTheme.Panel, 150),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(10, 5),
                Margin = new Thickness(0, 2),
                HorizontalAlignment = HorizontalAlignment.Center,
                Child = new TextBlock
                {
                    Text = message.Text,
                    FontFamily = UiTheme.Font,
                    FontSize = 10.5,
                    Foreground = UiTheme.S(color),
                    TextWrapping = TextWrapping.Wrap,
                    TextAlignment = TextAlignment.Center
                }
            };
        }

        bool mention = !message.IsOwn && !string.IsNullOrWhiteSpace(_vm.CurrentUser) &&
                       message.Text.Contains("@" + _vm.CurrentUser, StringComparison.OrdinalIgnoreCase);

        var row = new Border
        {
            Background = UiTheme.S(0, 0, 0, 0),
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(8, 5),
            Margin = new Thickness(0, 1)
        };

        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };

        var avatar = UiTheme.Avatar(message.Author, 38);
        avatar.Margin = new Thickness(0, 2, 11, 0);
        avatar.VerticalAlignment = VerticalAlignment.Top;
        grid.Children.Add(avatar);

        var content = new StackPanel { VerticalAlignment = VerticalAlignment.Top };
        var meta = new StackPanel { Orientation = Orientation.Horizontal };
        meta.Children.Add(new TextBlock
        {
            Text = message.Author,
            FontFamily = UiTheme.Font,
            FontSize = 12,
            FontWeight = FontWeight.SemiBold,
            Foreground = UiTheme.S(mention ? UiTheme.Yellow : UiTheme.Text)
        });
        meta.Children.Add(new TextBlock
        {
            Text = message.DisplayTime,
            FontFamily = UiTheme.Font,
            FontSize = 9.5,
            Foreground = UiTheme.S(UiTheme.Faint),
            Margin = new Thickness(8, 1, 0, 0)
        });
        if (message.IsOwn)
        {
            meta.Children.Add(new TextBlock
            {
                Text = "ВЫ",
                FontFamily = UiTheme.Font,
                FontSize = 8,
                FontWeight = FontWeight.Bold,
                Foreground = UiTheme.S(UiTheme.Violet),
                Margin = new Thickness(7, 2, 0, 0)
            });
        }
        if (mention)
        {
            meta.Children.Add(new TextBlock
            {
                Text = "@ ВАС",
                FontFamily = UiTheme.Font,
                FontSize = 8,
                FontWeight = FontWeight.Bold,
                Foreground = UiTheme.S(UiTheme.Yellow),
                Margin = new Thickness(7, 2, 0, 0)
            });
        }
        content.Children.Add(meta);
        content.Children.Add(new TextBlock
        {
            Text = message.Text,
            FontFamily = UiTheme.Font,
            FontSize = 13,
            LineHeight = 19,
            Foreground = UiTheme.S(mention ? Colors.White : UiTheme.Text),
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 3, 0, 0)
        });

        if (message.Attachments.Count > 0)
        {
            var attachments = new WrapPanel { Margin = new Thickness(0, 5, 0, 0) };
            foreach (var attachment in message.Attachments)
            {
                var chip = new Button
                {
                    Background = UiTheme.S(UiTheme.Rail),
                    BorderBrush = UiTheme.S(UiTheme.Stroke),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(6),
                    Padding = new Thickness(9, 5),
                    Margin = new Thickness(0, 0, 6, 6),
                    Content = new TextBlock
                    {
                        Text = $"📎 {attachment.Name} · {attachment.SizeLabel}",
                        FontFamily = UiTheme.Font,
                        FontSize = 10.5,
                        Foreground = UiTheme.S(UiTheme.Cyan)
                    },
                    Cursor = new Cursor(StandardCursorType.Hand)
                };
                ToolTip.SetTip(chip, "Открыть или скачать вложение");
                chip.Click += (_, _) => _vm.OpenAttachment(attachment);
                attachments.Children.Add(chip);
            }
            content.Children.Add(attachments);
        }
        Grid.SetColumn(content, 1);
        grid.Children.Add(content);

        var actions = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(11, 0, 0, 0),
            Opacity = 0.45
        };
        var reply = LinkButton("Ответить", UiTheme.Muted);
        reply.Click += (_, _) => StartReply(message);
        actions.Children.Add(reply);

        var task = LinkButton("Создать задачу", UiTheme.Violet);
        task.Click += async (_, _) => await OpenTaskFromMessage(message);
        actions.Children.Add(task);

        Grid.SetColumn(actions, 2);
        grid.Children.Add(actions);

        row.Child = grid;
        row.PointerEntered += (_, _) =>
        {
            row.Background = UiTheme.Hover();
            actions.Opacity = 1;
        };
        row.PointerExited += (_, _) =>
        {
            row.Background = UiTheme.S(0, 0, 0, 0);
            actions.Opacity = 0.45;
        };

        return row;
    }

    private Control BuildComposer()
    {
        var shell = new Border
        {
            Background = UiTheme.S(UiTheme.Main),
            BorderBrush = UiTheme.S(UiTheme.Stroke),
            BorderThickness = new Thickness(0, 1, 0, 0),
            Padding = new Thickness(18, 10, 18, 10)
        };

        var stack = new StackPanel();

        _replyBanner = new Border
        {
            Background = UiTheme.S(UiTheme.Panel),
            BorderBrush = UiTheme.S(UiTheme.Violet),
            BorderThickness = new Thickness(3, 0, 0, 0),
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(10, 6),
            Margin = new Thickness(0, 0, 0, 6),
            IsVisible = false
        };
        var replyRow = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        _replyName = new TextBlock
        {
            FontFamily = UiTheme.Font,
            FontSize = 10.5,
            Foreground = UiTheme.S(UiTheme.Muted),
            VerticalAlignment = VerticalAlignment.Center
        };
        replyRow.Children.Add(_replyName);
        var cancelReply = LinkButton("Отмена", UiTheme.Faint);
        cancelReply.Click += (_, _) => CancelReply();
        Grid.SetColumn(cancelReply, 1);
        replyRow.Children.Add(cancelReply);
        _replyBanner.Child = replyRow;
        stack.Children.Add(_replyBanner);

        _attachBar = new Border
        {
            Background = UiTheme.S(UiTheme.Panel),
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(8, 5),
            Margin = new Thickness(0, 0, 0, 6),
            IsVisible = false
        };
        _attachChips = new StackPanel { Orientation = Orientation.Horizontal };
        _attachBar.Child = _attachChips;
        stack.Children.Add(_attachBar);

        var row = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };
        var attach = IconButton("m21 12.5-8.5 8.5a6 6 0 0 1-8.5-8.5l9-9a4 4 0 0 1 5.7 5.7l-9 9a2 2 0 0 1-2.8-2.8l8.2-8.2", 18, "Прикрепить файл");
        attach.Width = 40;
        attach.Height = 42;
        attach.Background = UiTheme.S(0, 0, 0, 0);
        attach.Margin = new Thickness(0, 0, 8, 0);
        attach.Click += async (_, _) => await AttachFilesAsync();
        row.Children.Add(attach);

        _messageInput = new TextBox
        {
            Watermark = "Написать в #общий",
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            MinHeight = 42,
            MaxHeight = 120,
            FontFamily = UiTheme.Font,
            FontSize = 13,
            Background = UiTheme.S(UiTheme.SurfaceLight),
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(12, 11),
            Foreground = UiTheme.S(UiTheme.Text),
            CaretBrush = UiTheme.S(UiTheme.Violet),
            SelectionBrush = UiTheme.S(UiTheme.Violet, 110)
        };
        _messageInput.AddHandler(InputElement.KeyDownEvent,
            (_, e) => OnMessageKeyDown(_messageInput, (KeyEventArgs)e), RoutingStrategies.Tunnel);
        Grid.SetColumn(_messageInput, 1);
        row.Children.Add(_messageInput);

        var send = new Button
        {
            Width = 42,
            Height = 42,
            Margin = new Thickness(8, 0, 0, 0),
            CornerRadius = new CornerRadius(8),
            BorderThickness = new Thickness(0),
            Background = UiTheme.S(UiTheme.Violet),
            Cursor = new Cursor(StandardCursorType.Hand),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            Content = LineIcon("M22 2 11 13M22 2l-7 20-4-9-9-4 20-7Z", 18, UiTheme.S(Colors.White))
        };
        ToolTip.SetTip(send, "Отправить (Enter)");
        send.PointerEntered += (_, _) => send.Background = UiTheme.S(UiTheme.Blue);
        send.PointerExited += (_, _) => send.Background = UiTheme.S(UiTheme.Violet);
        send.Click += (_, _) => SendCurrentMessage();
        Grid.SetColumn(send, 2);
        row.Children.Add(send);
        stack.Children.Add(row);

        var hint = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(48, 6, 0, 0) };
        hint.Children.Add(new TextBlock
        {
            Text = "Enter — отправить · Shift+Enter — новая строка",
            FontFamily = UiTheme.Font,
            FontSize = 9.5,
            Foreground = UiTheme.S(UiTheme.Faint),
            VerticalAlignment = VerticalAlignment.Center
        });
        var helpChip = LinkButton("Справка команд", UiTheme.Violet);
        helpChip.Margin = new Thickness(12, 0, 0, 0);
        helpChip.Click += (_, _) => OpenCommandHelp();
        hint.Children.Add(helpChip);
        stack.Children.Add(hint);

        shell.Child = stack;
        return shell;
    }

    private void OnMessageKeyDown(object? sender, KeyEventArgs e)
    {
        if ((e.Key != Key.Enter && e.Key != Key.Return) || e.KeyModifiers.HasFlag(KeyModifiers.Shift)) return;
        e.Handled = true;
        SendCurrentMessage();
    }

    private void SendCurrentMessage()
    {
        string text = (_messageInput.Text ?? "").Trim();
        if (text.Length == 0 && _attachments.Count == 0) return;

        string payload = _replyTarget is not null ? $"@{_replyTarget.Author}, {text}" : text;
        var paths = _attachments.Select(item => item.Path).ToList();

        _messageInput.Text = "";
        _attachments.Clear();
        _replyTarget = null;
        _replyBanner.IsVisible = false;
        RenderAttachments();
        _followTail = true;
        SetJumpButtonVisible(false);
        _ = _vm.SendMessageAsync(payload, paths);
    }

    private void StartReply(ChatMessage message)
    {
        _replyTarget = message;
        string snippet = message.Text.Length > 56 ? message.Text[..56] + "…" : message.Text;
        _replyName.Text = $"Ответ {message.Author}: {snippet}";
        _replyBanner.IsVisible = true;
        _messageInput.Focus();
    }

    private void CancelReply()
    {
        _replyTarget = null;
        _replyBanner.IsVisible = false;
    }

    private async Task AttachFilesAsync()
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Прикрепить файлы",
            AllowMultiple = true
        });

        foreach (var file in files)
        {
            if (_attachments.Count >= 5) break;
            string path = file.TryGetLocalPath() ?? "";
            if (string.IsNullOrWhiteSpace(path)) continue;
            if (File.Exists(path) && _attachments.All(item => !item.Path.Equals(path, StringComparison.OrdinalIgnoreCase)))
                _attachments.Add((file.Name, path));
        }

        RenderAttachments();
    }

    private void RenderAttachments()
    {
        if (_attachChips is null) return;
        _attachChips.Children.Clear();
        _attachBar.IsVisible = _attachments.Count > 0;

        foreach (var file in _attachments.ToList())
        {
            var chip = new Border
            {
                Background = UiTheme.S(UiTheme.SurfaceLight),
                CornerRadius = new CornerRadius(5),
                Padding = new Thickness(8, 3),
                Margin = new Thickness(0, 0, 6, 0)
            };
            var chipRow = new StackPanel { Orientation = Orientation.Horizontal };
            chipRow.Children.Add(new TextBlock
            {
                Text = "📎 " + file.Name,
                FontFamily = UiTheme.Font,
                FontSize = 10,
                Foreground = UiTheme.S(UiTheme.Text),
                VerticalAlignment = VerticalAlignment.Center
            });
            var remove = LinkButton("×", UiTheme.Faint);
            remove.Margin = new Thickness(6, 0, 0, 0);
            var captured = file;
            remove.Click += (_, _) =>
            {
                _attachments.Remove(captured);
                RenderAttachments();
            };
            chipRow.Children.Add(remove);
            chip.Child = chipRow;
            _attachChips.Children.Add(chip);
        }
    }

    // ------------------------------------------------------------------ Скрам-доска

    private Control BuildTasksPanel()
    {
        var panel = new Grid
        {
            RowDefinitions = new RowDefinitions("Auto,*"),
            Background = UiTheme.S(UiTheme.Main)
        };

        _sprintHost = new StackPanel();
        panel.Children.Add(_sprintHost);

        _boardHost = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Margin = new Thickness(12, 0, 12, 12),
            VerticalAlignment = VerticalAlignment.Top
        };

        var scroll = new ScrollViewer
        {
            Content = _boardHost,
            HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto
        };
        Grid.SetRow(scroll, 1);
        panel.Children.Add(scroll);

        RenderSprint();
        RenderBoard();
        return panel;
    }

    private void RenderSprint()
    {
        if (_sprintHost is null) return;
        _sprintHost.Children.Clear();

        var sprint = _board.Sprint;
        var card = new Border
        {
            Background = UiTheme.S(UiTheme.Panel),
            BorderBrush = UiTheme.S(UiTheme.Stroke),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(15, 11),
            Margin = new Thickness(12, 10, 12, 8)
        };
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };

        var left = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        var nameRow = new StackPanel { Orientation = Orientation.Horizontal };

        if (sprint is null)
        {
            nameRow.Children.Add(new TextBlock
            {
                Text = "Спринт не создан",
                FontFamily = UiTheme.Font,
                FontSize = 14,
                FontWeight = FontWeight.Bold,
                Foreground = UiTheme.S(UiTheme.Text)
            });
            left.Children.Add(nameRow);
            left.Children.Add(new TextBlock
            {
                Text = "Создайте спринт, чтобы видеть прогресс команды.",
                FontFamily = UiTheme.Font,
                FontSize = 10.5,
                Foreground = UiTheme.S(UiTheme.Muted),
                Margin = new Thickness(0, 3, 0, 0)
            });
        }
        else
        {
            nameRow.Children.Add(new TextBlock
            {
                Text = sprint.Name,
                FontFamily = UiTheme.Font,
                FontSize = 14,
                FontWeight = FontWeight.Bold,
                Foreground = UiTheme.S(UiTheme.Text)
            });
            nameRow.Children.Add(new Border
            {
                Background = UiTheme.S(UiTheme.Yellow),
                CornerRadius = new CornerRadius(999),
                Padding = new Thickness(7, 1),
                Margin = new Thickness(9, 1, 0, 0),
                Child = new TextBlock
                {
                    Text = "АКТИВЕН",
                    FontFamily = UiTheme.Font,
                    FontSize = 7.5,
                    FontWeight = FontWeight.Bold,
                    Foreground = UiTheme.S(UiTheme.Rail)
                }
            });
            left.Children.Add(nameRow);
            left.Children.Add(new TextBlock
            {
                Text = sprint.Goal,
                FontFamily = UiTheme.Font,
                FontSize = 10.5,
                Foreground = UiTheme.S(UiTheme.Muted),
                TextTrimming = TextTrimming.CharacterEllipsis,
                MaxWidth = 480,
                Margin = new Thickness(0, 3, 0, 0)
            });
            left.Children.Add(new TextBlock
            {
                Text = $"{sprint.DateLabel} · {_board.DoneCount} из {_board.TotalCount} задач готово",
                FontFamily = UiTheme.Font,
                FontSize = 9.5,
                Foreground = UiTheme.S(UiTheme.Faint),
                Margin = new Thickness(0, 2, 0, 0)
            });
        }

        grid.Children.Add(left);

        var right = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center
        };

        if (sprint is not null)
        {
            var progress = new StackPanel { Margin = new Thickness(14, 0, 16, 0), VerticalAlignment = VerticalAlignment.Center };
            progress.Children.Add(new TextBlock
            {
                Text = $"{Math.Round(_board.SprintProgress * 100)}%",
                FontFamily = UiTheme.Font,
                FontSize = 13,
                FontWeight = FontWeight.Bold,
                Foreground = UiTheme.S(_board.SprintProgress >= 1 ? UiTheme.Cyan : UiTheme.Text),
                HorizontalAlignment = HorizontalAlignment.Right
            });
            progress.Children.Add(BuildProgressTrack(190, _board.SprintProgress));
            right.Children.Add(progress);
        }

        var addTask = PrimaryButton("＋ Задача", 32);
        addTask.Padding = new Thickness(13, 0);
        addTask.Margin = new Thickness(0, 0, 8, 0);
        addTask.Click += async (_, _) => await ShowTaskEditor(null, TaskStatus.Backlog, "", "");
        right.Children.Add(addTask);

        if (sprint is not null)
        {
            var deleteSprint = SecondaryButton("Удалить спринт", 32);
            deleteSprint.Padding = new Thickness(13, 0);
            deleteSprint.Margin = new Thickness(0, 0, 8, 0);
            deleteSprint.Click += (_, _) =>
            {
                _board.DeleteSprint(Actor);
                _selectedTaskId = null;
                RenderSprint();
                RenderBoard();
                RenderContext();
                UpdateHeader();
                Toast("Спринт удалён");
            };
            right.Children.Add(deleteSprint);
        }

        var newSprint = SecondaryButton(sprint is null ? "Создать спринт" : "Новый спринт", 32);
        newSprint.Padding = new Thickness(13, 0);
        newSprint.Click += async (_, _) => await OpenSprintDialog();
        right.Children.Add(newSprint);

        Grid.SetColumn(right, 1);
        grid.Children.Add(right);
        card.Child = grid;
        _sprintHost.Children.Add(card);
    }

    private static Control BuildProgressTrack(double width, double ratio)
    {
        var track = new Border
        {
            Width = width,
            Height = 7,
            Background = UiTheme.S(UiTheme.Rail),
            CornerRadius = new CornerRadius(4),
            Margin = new Thickness(0, 5, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Right
        };
        var fill = new Border
        {
            Width = Math.Clamp(width * ratio, 0, width),
            Height = 7,
            Background = UiTheme.S(ratio >= 1 ? UiTheme.Cyan : UiTheme.Violet),
            CornerRadius = new CornerRadius(4),
            HorizontalAlignment = HorizontalAlignment.Left
        };
        var overlay = new Grid();
        overlay.Children.Add(track);
        overlay.Children.Add(fill);
        return overlay;
    }

    private void RenderBoard()
    {
        if (_boardHost is null) return;
        _boardHost.Children.Clear();

        foreach (TaskStatus status in Enum.GetValues<TaskStatus>())
            _boardHost.Children.Add(BuildBoardColumn(status));
    }

    private Control BuildBoardColumn(TaskStatus status)
    {
        var column = new Border
        {
            Width = 282,
            Background = UiTheme.S(UiTheme.Rail),
            BorderBrush = UiTheme.S(UiTheme.Stroke),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(9),
            Margin = new Thickness(0, 0, 10, 0),
            VerticalAlignment = VerticalAlignment.Top
        };

        var grid = new Grid { RowDefinitions = new RowDefinitions("Auto,Auto") };
        var header = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };

        header.Children.Add(new TextBlock
        {
            Text = "●",
            FontFamily = UiTheme.Font,
            FontSize = 11,
            Foreground = UiTheme.S(StatusColor(status)),
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(1, 0, 7, 0)
        });

        var titleRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        titleRow.Children.Add(new TextBlock
        {
            Text = TaskBoard.Label(status),
            FontFamily = UiTheme.Font,
            FontSize = 11,
            FontWeight = FontWeight.Bold,
            Foreground = UiTheme.S(UiTheme.Text),
            VerticalAlignment = VerticalAlignment.Center
        });
        titleRow.Children.Add(new TextBlock
        {
            Text = _board.Tasks.Count(task => task.Status == status).ToString(),
            FontFamily = UiTheme.Font,
            FontSize = 9.5,
            Foreground = UiTheme.S(UiTheme.Faint),
            Margin = new Thickness(6, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center
        });
        Grid.SetColumn(titleRow, 1);
        header.Children.Add(titleRow);

        var add = IconButton("M12 5v14M5 12h14", 14, "Добавить задачу");
        add.Width = 24;
        add.Height = 24;
        add.Background = UiTheme.S(0, 0, 0, 0);
        add.Click += async (_, _) => await ShowTaskEditor(null, status, "", "");
        Grid.SetColumn(add, 2);
        header.Children.Add(add);
        grid.Children.Add(header);

        var cards = new StackPanel { Margin = new Thickness(0, 8, 0, 0), MinHeight = 42 };
        var tasks = _board.Tasks
            .Where(task => task.Status == status)
            .OrderBy(task => task.Priority == TaskPriority.Critical ? 0 : 1)
            .ThenBy(task => task.Deadline ?? DateTime.MaxValue)
            .ToList();

        if (tasks.Count == 0)
        {
            cards.Children.Add(new Border
            {
                Background = UiTheme.S(0, 0, 0, 0),
                BorderBrush = UiTheme.S(UiTheme.Stroke),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(10, 16),
                Child = new TextBlock
                {
                    Text = "Перетащите задачу сюда",
                    FontFamily = UiTheme.Font,
                    FontSize = 10,
                    Foreground = UiTheme.S(UiTheme.Faint),
                    HorizontalAlignment = HorizontalAlignment.Center
                }
            });
        }
        else
        {
            foreach (var task in tasks) cards.Children.Add(BuildTaskCard(task));
        }

        Grid.SetRow(cards, 1);
        grid.Children.Add(cards);
        column.Child = grid;

        AttachTaskDrop(column, status);
        return column;
    }

    private static Color StatusColor(TaskStatus status) => status switch
    {
        TaskStatus.Backlog => UiTheme.Faint,
        TaskStatus.InProgress => UiTheme.Violet,
        TaskStatus.Review => UiTheme.Yellow,
        TaskStatus.Done => UiTheme.Cyan,
        _ => UiTheme.Muted
    };

    private Control BuildTaskCard(TaskCard task)
    {
        bool selected = task.Id == _selectedTaskId;
        var card = new Border
        {
            Background = UiTheme.S(selected ? UiTheme.Selection : UiTheme.SurfaceLight),
            BorderBrush = UiTheme.S(selected ? UiTheme.Violet : UiTheme.Stroke),
            BorderThickness = new Thickness(selected ? 2 : 1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(10, 8),
            Margin = new Thickness(0, 0, 0, 7),
            Cursor = new Cursor(StandardCursorType.Hand)
        };

        var stack = new StackPanel();

        var top = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };
        top.Children.Add(new TextBlock
        {
            Text = "●",
            FontFamily = UiTheme.Font,
            FontSize = 10,
            Foreground = UiTheme.S(task.PriorityColor),
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(1, 0, 6, 0)
        });
        top.Children.Add(new TextBlock
        {
            Text = task.Id + " · " + task.PriorityLabel,
            FontFamily = UiTheme.Font,
            FontSize = 8.5,
            Foreground = UiTheme.S(UiTheme.Faint),
            VerticalAlignment = VerticalAlignment.Center
        });
        Grid.SetColumn(top.Children[1], 1);

        var drag = new Border
        {
            Background = UiTheme.S(0, 0, 0, 0),
            Padding = new Thickness(4, 0),
            Cursor = new Cursor(StandardCursorType.SizeAll),
            Child = new TextBlock
            {
                Text = "⠿",
                FontFamily = UiTheme.Font,
                FontSize = 12,
                Foreground = UiTheme.S(UiTheme.Faint)
            }
        };
        ToolTip.SetTip(drag, "Перетащить задачу");
        drag.PointerPressed += async (_, e) =>
        {
            if (!e.GetCurrentPoint(drag).Properties.IsLeftButtonPressed) return;
            e.Handled = true;
            var data = new DataObject();
            data.Set(TaskDragFormat, task.Id);
            await DragDrop.DoDragDrop(e, data, DragDropEffects.Move);
        };
        Grid.SetColumn(drag, 2);
        top.Children.Add(drag);
        stack.Children.Add(top);

        stack.Children.Add(new TextBlock
        {
            Text = task.Title,
            FontFamily = UiTheme.Font,
            FontSize = 12.5,
            FontWeight = FontWeight.SemiBold,
            Foreground = UiTheme.S(UiTheme.Text),
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 5, 0, 0)
        });

        if (!string.IsNullOrWhiteSpace(task.Description))
        {
            stack.Children.Add(new TextBlock
            {
                Text = task.Description,
                FontFamily = UiTheme.Font,
                FontSize = 10,
                LineHeight = 14,
                Foreground = UiTheme.S(UiTheme.Muted),
                TextWrapping = TextWrapping.Wrap,
                MaxLines = 2,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(0, 3, 0, 0)
            });
        }

        var footer = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Margin = new Thickness(0, 8, 0, 0) };
        footer.Children.Add(new TextBlock
        {
            Text = task.IsOverdue ? $"⚠ {task.DeadlineLabel}" : task.DeadlineLabel,
            FontFamily = UiTheme.Font,
            FontSize = 9.5,
            Foreground = UiTheme.S(task.IsOverdue ? UiTheme.Error : UiTheme.Faint),
            VerticalAlignment = VerticalAlignment.Center
        });

        var assignee = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        if (task.HasAssignee)
        {
            assignee.Children.Add(UiTheme.Avatar(task.Assignee, 19));
            assignee.Children.Add(new TextBlock
            {
                Text = task.Assignee.Equals(Actor, StringComparison.OrdinalIgnoreCase) ? "Вы" : task.Assignee,
                FontFamily = UiTheme.Font,
                FontSize = 9.5,
                Foreground = UiTheme.S(UiTheme.Muted),
                Margin = new Thickness(5, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center
            });
        }
        else
        {
            assignee.Children.Add(new Border
            {
                Width = 19,
                Height = 19,
                CornerRadius = new CornerRadius(10),
                BorderBrush = UiTheme.S(UiTheme.Faint),
                BorderThickness = new Thickness(1),
                Child = new TextBlock
                {
                    Text = "?",
                    FontFamily = UiTheme.Font,
                    FontSize = 9,
                    Foreground = UiTheme.S(UiTheme.Faint),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                }
            });
            assignee.Children.Add(new TextBlock
            {
                Text = "Не назначен",
                FontFamily = UiTheme.Font,
                FontSize = 9.5,
                Foreground = UiTheme.S(UiTheme.Faint),
                Margin = new Thickness(5, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center
            });
        }
        Grid.SetColumn(assignee, 1);
        footer.Children.Add(assignee);
        stack.Children.Add(footer);

        if (!task.HasAssignee)
        {
            var take = PrimaryButton("Взять в работу", 26);
            take.FontSize = 10;
            take.Margin = new Thickness(0, 8, 0, 0);
            take.Padding = new Thickness(10, 0);
            take.Click += (_, _) =>
            {
                _board.TakeTask(task, Actor);
                SelectTask(task);
                Toast($"Задача {task.Id} назначена на вас");
            };
            stack.Children.Add(take);
        }
        else if (task.Assignee.Equals(Actor, StringComparison.OrdinalIgnoreCase))
        {
            stack.Children.Add(new TextBlock
            {
                Text = "✓ Вы исполнитель",
                FontFamily = UiTheme.Font,
                FontSize = 9,
                Foreground = UiTheme.S(UiTheme.Cyan),
                Margin = new Thickness(0, 7, 0, 0)
            });
        }

        card.Child = stack;
        card.PointerPressed += (_, e) =>
        {
            if (e.Handled || IsInteractiveSource(e.Source)) return;
            SelectTask(task);
        };
        card.PointerEntered += (_, _) =>
        {
            if (task.Id != _selectedTaskId)
                card.Background = UiTheme.S(UiTheme.SurfaceLight);
        };
        card.PointerExited += (_, _) =>
        {
            if (task.Id != _selectedTaskId)
                card.Background = UiTheme.S(UiTheme.SurfaceLight);
        };

        return card;
    }

    private void AttachTaskDrop(Border column, TaskStatus status)
    {
        DragDrop.SetAllowDrop(column, true);

        void Reset()
        {
            column.BorderBrush = UiTheme.S(UiTheme.Stroke);
            column.Background = UiTheme.S(UiTheme.Rail);
        }

        column.AddHandler(DragDrop.DragOverEvent, (_, e) =>
        {
            if (e.Data.Contains(TaskDragFormat))
            {
                e.DragEffects = DragDropEffects.Move;
                column.BorderBrush = UiTheme.S(UiTheme.Violet);
                column.Background = UiTheme.S(UiTheme.Rail);
            }
            else
            {
                e.DragEffects = DragDropEffects.None;
            }
        });

        column.AddHandler(DragDrop.DragLeaveEvent, (_, _) => Reset());

        column.AddHandler(DragDrop.DropEvent, (_, e) =>
        {
            Reset();
            if (e.Data.Get(TaskDragFormat) is not string id) return;
            var task = _board.Tasks.FirstOrDefault(item => item.Id == id);
            if (task is null) return;

            e.Handled = true;
            _board.MoveTask(task, status, Actor);
            SelectTask(task);
            Toast($"{task.Id} → «{TaskBoard.Label(status)}»");
        });
    }

    private static bool IsInteractiveSource(object? source)
    {
        var control = source as Control;
        while (control is not null)
        {
            if (control is Button or TextBox or ComboBox or CheckBox or DatePicker) return true;
            control = control.Parent as Control;
        }

        return false;
    }

    private async Task OpenTaskFromMessage(ChatMessage message)
    {
        string text = message.Text.Trim();
        string title = text.Length <= 62 ? text : text[..59] + "…";
        string description = $"Из канала #{_vm.CurrentChannel}\nАвтор: {message.Author}\n\n{message.Text}";
        await ShowTaskEditor(null, TaskStatus.Backlog, title, description);
    }

    private async Task<TaskCard?> ShowTaskEditor(TaskCard? task, TaskStatus status, string title, string description)
    {
        var assignees = new List<string>();
        foreach (var user in _vm.OnlineUsers)
            if (!string.IsNullOrWhiteSpace(user.Name)) assignees.Add(user.Name);
        if (!string.IsNullOrWhiteSpace(Actor)) assignees.Add(Actor);
        foreach (var existing in _board.Tasks)
            if (!string.IsNullOrWhiteSpace(existing.Assignee)) assignees.Add(existing.Assignee);

        var editor = new TaskEditorWindow(
            _board,
            task,
            title,
            description,
            assignees.Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(name => name).ToList(),
            Actor);

        var result = await editor.ShowDialog<TaskCard?>(this);
        if (result is null) return null;

        SelectTask(result);
        SetViewMode(true);
        Toast(task is null ? $"Создана задача {result.Id}" : $"Задача {result.Id} обновлена");
        return result;
    }

    private async Task OpenSprintDialog()
    {
        var dialog = new SprintWindow(_board);
        if (await dialog.ShowDialog<bool>(this))
        {
            RenderSprint();
            RenderBoard();
            UpdateHeader();
            RenderContext();
            Toast($"Спринт «{_board.Sprint?.Name}» создан");
        }
    }

    // ------------------------------------------------------------------ Правая панель

    private void RenderContext()
    {
        if (_contextHost is null) return;

        // Пока пользователь печатает в поиске, обновляем только список,
        // иначе пересборка панели забирает фокус и каретку.
        if (!_tasksMode && _membersPanelRoot is not null &&
            ReferenceEquals(_contextHost.Content, _membersPanelRoot) &&
            _memberSearchBox?.IsFocused == true)
        {
            RefreshMembersList();
            return;
        }

        _contextHost.Content = _tasksMode ? BuildTaskDetails() : BuildMembersPanel();
    }

    private Control BuildMembersPanel()
    {
        var stack = new StackPanel { Margin = new Thickness(14, 14, 14, 18) };
        bool friends = _contextMode == ContextMode.Friends;

        var head = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        var titles = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        titles.Children.Add(new TextBlock
        {
            Text = friends ? "Друзья" : "Участники",
            FontFamily = UiTheme.Font,
            FontSize = 17,
            FontWeight = FontWeight.Bold,
            Foreground = UiTheme.S(UiTheme.Text)
        });
        _onlineHeader = new TextBlock
        {
            Text = friends ? _vm.OnlineLabel : MemberCountLabel(),
            FontFamily = UiTheme.Font,
            FontSize = 10.5,
            Foreground = UiTheme.S(UiTheme.Faint),
            Margin = new Thickness(0, 3, 0, 0)
        };
        titles.Children.Add(_onlineHeader);
        head.Children.Add(titles);

        var refresh = MiniIconButton("M21 12a9 9 0 1 1-2.64-6.36M21 3v6h-6", "Обновить список");
        refresh.VerticalAlignment = VerticalAlignment.Center;
        refresh.Click += (_, _) =>
        {
            _vm.RequestUsers();
            if (!friends) _vm.RequestChannels();
            Toast(friends ? "Обновляем список друзей…" : "Обновляем список участников…");
        };
        Grid.SetColumn(refresh, 1);
        head.Children.Add(refresh);
        stack.Children.Add(head);

        var tabs = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 12, 0, 0) };
        tabs.Children.Add(ContextTab("Друзья", friends, () =>
        {
            if (_contextMode == ContextMode.Friends) return;
            _contextMode = ContextMode.Friends;
            RenderContext();
        }));
        tabs.Children.Add(ContextTab("Участники", !friends, () =>
        {
            if (_contextMode == ContextMode.Members) return;
            _contextMode = ContextMode.Members;
            RenderContext();
        }));
        stack.Children.Add(tabs);

        var search = MakeTextBox(friends ? "Найти друга" : "Найти участника сервера");
        search.Height = 36;
        search.FontSize = 11;
        search.Padding = new Thickness(10, 0);
        search.Margin = new Thickness(0, 10, 0, 2);
        search.Text = _memberFilter;
        search.TextChanged += (_, _) =>
        {
            _memberFilter = search.Text ?? "";
            RefreshMembersList();
        };
        stack.Children.Add(search);

        var listHost = new StackPanel();
        stack.Children.Add(listHost);

        _membersPanelRoot = stack;
        _memberSearchBox = search;
        _memberListHost = listHost;
        RefreshMembersList();

        if (!friends && _vm.CurrentWorkspace is not null)
        {
            var manage = SecondaryButton("Управлять участниками", 34);
            manage.Margin = new Thickness(0, 10, 0, 0);
            manage.Click += async (_, _) => await ShowMembersDialog(_vm.CurrentWorkspace);
            stack.Children.Add(manage);
        }

        return stack;
    }

    private string MemberCountLabel()
    {
        int count = _vm.WorkspaceMembers.Count;
        return count == 1 ? "1 участник в пространстве" : $"{count} участников в пространстве";
    }

    private Button ContextTab(string text, bool active, Action click)
    {
        var button = new Button
        {
            Content = text,
            Height = 30,
            Padding = new Thickness(12, 0),
            Margin = new Thickness(0, 0, 6, 0),
            FontFamily = UiTheme.Font,
            FontSize = 11,
            FontWeight = active ? FontWeight.SemiBold : FontWeight.Normal,
            Foreground = UiTheme.S(active ? UiTheme.Text : UiTheme.Muted),
            Background = UiTheme.S(active ? UiTheme.Selection : Colors.Transparent),
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(7),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            Cursor = new Cursor(StandardCursorType.Hand)
        };
        button.Click += (_, _) => click();
        return button;
    }

    private void RefreshMembersList()
    {
        if (_memberListHost is null) return;

        var list = _memberListHost;
        bool friends = _contextMode == ContextMode.Friends;
        list.Children.Clear();
        if (_onlineHeader is not null)
            _onlineHeader.Text = friends ? _vm.OnlineLabel : MemberCountLabel();

        string filter = _memberFilter.Trim();
        bool Matches(string value) =>
            filter.Length == 0 || value.Contains(filter, StringComparison.OrdinalIgnoreCase);

        var onlineUsers = _vm.OnlineUsers
            .Where(user => Matches(user.Name) || Matches(user.Username))
            .ToList();
        var offlineUsers = _vm.OfflineUsers
            .Where(user => Matches(user.Name) || Matches(user.Username))
            .ToList();

        if (friends)
        {
            if (onlineUsers.Count == 0 && offlineUsers.Count == 0)
            {
                list.Children.Add(MembersEmptyState(
                    filter.Length == 0
                        ? "Список друзей обновится после подключения к серверу."
                        : $"По запросу «{filter}» никого не найдено."));
                return;
            }

            if (onlineUsers.Count > 0)
            {
                list.Children.Add(MemberSectionLabel($"В СЕТИ — {onlineUsers.Count}"));
                foreach (var user in onlineUsers)
                    list.Children.Add(BuildMemberRow(user, false));
            }

            if (offlineUsers.Count > 0)
            {
                list.Children.Add(MemberSectionLabel($"НЕ В СЕТИ — {offlineUsers.Count}"));
                foreach (var user in offlineUsers)
                    list.Children.Add(BuildMemberRow(user, true));
            }

            return;
        }

        var members = _vm.WorkspaceMembers
            .Where(member => Matches(member.Name) || Matches(member.Username))
            .OrderByDescending(member => member.IsOnline || member.Presence == "online")
            .ThenBy(member => member.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        if (members.Count == 0)
        {
            list.Children.Add(MembersEmptyState(
                _vm.WorkspaceMembers.Count == 0
                    ? "Участники появятся, когда пространство загрузится."
                    : $"По запросу «{filter}» никого не найдено."));
            return;
        }

        var onlineMembers = members.Where(member => member.IsOnline || member.Presence == "online").ToList();
        var otherMembers = members.Where(member => !member.IsOnline && member.Presence != "online").ToList();

        if (onlineMembers.Count > 0)
        {
            list.Children.Add(MemberSectionLabel($"УЧАСТНИКИ В СЕТИ — {onlineMembers.Count}"));
            foreach (var member in onlineMembers)
                list.Children.Add(BuildWorkspaceMemberRow(member));
        }

        if (otherMembers.Count > 0)
        {
            list.Children.Add(MemberSectionLabel($"УЧАСТНИКИ — {otherMembers.Count}"));
            foreach (var member in otherMembers)
                list.Children.Add(BuildWorkspaceMemberRow(member));
        }
    }

    private static Border MembersEmptyState(string text) => new()
    {
        Background = UiTheme.S(UiTheme.Rail),
        CornerRadius = new CornerRadius(8),
        Padding = new Thickness(12, 14),
        Margin = new Thickness(0, 10, 0, 0),
        Child = new TextBlock
        {
            Text = text,
            FontFamily = UiTheme.Font,
            FontSize = 10.5,
            LineHeight = 16,
            Foreground = UiTheme.S(UiTheme.Muted),
            TextWrapping = TextWrapping.Wrap
        }
    };

    private Control BuildWorkspaceMemberRow(MemberInfo member)
    {
        bool online = member.IsOnline || member.Presence == "online";
        bool isSelf = string.Equals(member.Username, _vm.CurrentUser, StringComparison.OrdinalIgnoreCase);
        string display = string.IsNullOrWhiteSpace(member.Name) ? member.Username : member.Name;

        var row = new Button
        {
            Height = 42,
            Padding = new Thickness(6, 0),
            Margin = new Thickness(0, 1),
            Background = UiTheme.S(0, 0, 0, 0),
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(6),
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Center,
            Opacity = online ? 1 : 0.72,
            Cursor = new Cursor(StandardCursorType.Hand)
        };
        var content = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };
        content.Children.Add(UiTheme.Avatar(display, 30));
        var info = new StackPanel
        {
            Margin = new Thickness(9, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
        info.Children.Add(new TextBlock
        {
            Text = display + (isSelf ? " · вы" : ""),
            FontFamily = UiTheme.Font,
            FontSize = 11.5,
            FontWeight = FontWeight.SemiBold,
            Foreground = UiTheme.S(online ? UiTheme.Text : UiTheme.Muted),
            TextTrimming = TextTrimming.CharacterEllipsis
        });
        info.Children.Add(new TextBlock
        {
            Text = $"{member.RoleLabel} · {member.PresenceLabel}",
            FontFamily = UiTheme.Font,
            FontSize = 9,
            Foreground = UiTheme.S(member.IsOwner ? UiTheme.Yellow : UiTheme.Muted),
            TextTrimming = TextTrimming.CharacterEllipsis
        });
        Grid.SetColumn(info, 1);
        content.Children.Add(info);

        var dot = PresenceDot(member.Presence, member.IsOnline, member.PresenceLabel, 11);
        Grid.SetColumn(dot, 2);
        content.Children.Add(dot);

        row.Content = content;
        row.Click += (_, _) => OpenUserProfile(member.Username);
        row.PointerEntered += (_, _) => row.Background = UiTheme.S(UiTheme.SurfaceLight);
        row.PointerExited += (_, _) => row.Background = UiTheme.S(0, 0, 0, 0);
        return row;
    }

    private static TextBlock MemberSectionLabel(string text) => new()
    {
        Text = text,
        FontFamily = UiTheme.Font,
        FontSize = 9,
        FontWeight = FontWeight.SemiBold,
        Foreground = UiTheme.S(UiTheme.Faint),
        Margin = new Thickness(4, 10, 0, 5)
    };

    private Control BuildMemberRow(OnlineUser user, bool offline)
    {
        var row = new Button
        {
            Height = 42,
            Padding = new Thickness(6, 0),
            Margin = new Thickness(0, 1),
            Background = UiTheme.S(0, 0, 0, 0),
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(6),
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Center,
            Opacity = offline ? 0.68 : 1,
            Cursor = new Cursor(StandardCursorType.Hand)
        };
        var content = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };
        content.Children.Add(UiTheme.Avatar(user.Name, 30));
        var info = new StackPanel
        {
            Margin = new Thickness(9, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
        info.Children.Add(new TextBlock
        {
            Text = user.Name + (user.IsSelf ? " · вы" : ""),
            FontFamily = UiTheme.Font,
            FontSize = 11.5,
            FontWeight = FontWeight.SemiBold,
            Foreground = UiTheme.S(offline ? UiTheme.Muted : UiTheme.Text),
            TextTrimming = TextTrimming.CharacterEllipsis
        });
        info.Children.Add(new TextBlock
        {
            Text = $"{user.RoleLabel} · {user.PresenceLabel}",
            FontFamily = UiTheme.Font,
            FontSize = 9,
            Foreground = UiTheme.S(user.IsAdmin && !offline ? UiTheme.Violet : UiTheme.Muted),
            TextTrimming = TextTrimming.CharacterEllipsis
        });
        Grid.SetColumn(info, 1);
        content.Children.Add(info);

        var dot = PresenceDot(user.Presence, user.PresenceLabel, 11);
        Grid.SetColumn(dot, 2);
        content.Children.Add(dot);

        row.Content = content;
        string name = user.Name;
        string username = user.Username;
        row.Click += (_, _) =>
        {
            if (user.IsSelf)
            {
                OpenUserProfile(name);
                return;
            }
            if (offline) Toast($"{name} сейчас не в сети — сообщение всё равно доставится");
            _vm.OpenDmWith(username);
            SetMainView(MainView.Direct);
        };
        row.PointerEntered += (_, _) => row.Background = UiTheme.S(UiTheme.SurfaceLight);
        row.PointerExited += (_, _) => row.Background = UiTheme.S(0, 0, 0, 0);
        return row;
    }
    private static TextBlock PresenceDot(UserPresence presence, string tooltip, double size = 10) =>
        PresenceDot(presence switch
        {
            UserPresence.Online => "online",
            UserPresence.DoNotDisturb => "dnd",
            _ => "offline"
        }, presence != UserPresence.Offline, tooltip, size);

    /// <summary>Цветная точка присутствия вместо эмодзи — одинаково читается во всех темах.</summary>
    private static TextBlock PresenceDot(string presence, bool online, string tooltip, double size = 10)
    {
        Color color = presence switch
        {
            "online" => UiTheme.Cyan,
            "dnd" => UiTheme.Error,
            _ => online ? UiTheme.Cyan : UiTheme.Faint
        };
        var dot = new TextBlock
        {
            Text = "●",
            FontFamily = UiTheme.Font,
            FontSize = size,
            Foreground = UiTheme.S(color),
            VerticalAlignment = VerticalAlignment.Center
        };
        ToolTip.SetTip(dot, tooltip);
        return dot;
    }

    /// <summary>
    /// Центральная панель личного диалога: собеседник, история сообщений и
    /// собственный композер. Не использует каналы и пространства.
    /// </summary>
    private Control BuildDmPanel()
    {
        var root = new Grid
        {
            RowDefinitions = new RowDefinitions("Auto,*,Auto"),
            Background = UiTheme.S(UiTheme.Main)
        };

        var head = new Border
        {
            Background = UiTheme.S(UiTheme.Main),
            BorderBrush = UiTheme.S(UiTheme.Stroke),
            BorderThickness = new Thickness(0, 0, 0, 1),
            Padding = new Thickness(20, 10, 16, 10)
        };
        var headGrid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };
        _dmAvatarHost = new ContentControl { Content = UiTheme.Avatar("?", 36), VerticalAlignment = VerticalAlignment.Center };
        headGrid.Children.Add(_dmAvatarHost);

        var titles = new StackPanel { Margin = new Thickness(11, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        _dmHeaderTitle = new TextBlock
        {
            Text = "Личный диалог",
            FontFamily = UiTheme.Font,
            FontSize = 15,
            FontWeight = FontWeight.Bold,
            Foreground = UiTheme.S(UiTheme.Text),
            TextTrimming = TextTrimming.CharacterEllipsis
        };
        _dmHeaderSubtitle = new TextBlock
        {
            Text = "Выберите человека в списке слева",
            FontFamily = UiTheme.Font,
            FontSize = 10.5,
            Foreground = UiTheme.S(UiTheme.Muted),
            Margin = new Thickness(0, 1, 0, 0),
            TextTrimming = TextTrimming.CharacterEllipsis
        };
        titles.Children.Add(_dmHeaderTitle);
        titles.Children.Add(_dmHeaderSubtitle);
        Grid.SetColumn(titles, 1);
        headGrid.Children.Add(titles);

        var actions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        var profile = SecondaryButton("Профиль", 30);
        profile.Margin = new Thickness(0, 0, 6, 0);
        profile.Click += (_, _) =>
        {
            if (_vm.CurrentDm is not null) OpenUserProfile(_vm.CurrentDm.PeerUsername);
        };
        actions.Children.Add(profile);

        var back = SecondaryButton("К друзьям", 30);
        back.Click += (_, _) => ShowFriendsHome();
        actions.Children.Add(back);
        Grid.SetColumn(actions, 2);
        headGrid.Children.Add(actions);
        head.Child = headGrid;
        root.Children.Add(head);

        var area = new Grid();
        _dmScroll = new ScrollViewer
        {
            VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled
        };
        _dmFeed = new ItemsControl
        {
            ItemsSource = _vm.DmMessages,
            ItemTemplate = new FuncDataTemplate<ChatMessage>((message, _) => BuildMessageView(message), false),
            MaxWidth = 1000,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(12, 8, 12, 14)
        };
        _dmScroll.Content = _dmFeed;
        area.Children.Add(_dmScroll);

        var emptyStack = new StackPanel
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            MaxWidth = 380
        };
        emptyStack.Children.Add(new Border
        {
            Width = 54,
            Height = 54,
            CornerRadius = new CornerRadius(18),
            Background = UiTheme.S(UiTheme.Cyan, 28),
            BorderBrush = UiTheme.S(UiTheme.Cyan, 66),
            BorderThickness = new Thickness(1),
            HorizontalAlignment = HorizontalAlignment.Center,
            Child = LineIcon("M21 15a4 4 0 0 1-4 4H8l-5 3V7a4 4 0 0 1 4-4h10a4 4 0 0 1 4 4Z", 24, UiTheme.S(UiTheme.Cyan))
        });
        _dmEmptyHint = new TextBlock
        {
            Text = "Выберите человека слева или откройте друга из списка.",
            FontFamily = UiTheme.Font,
            FontSize = 11.5,
            LineHeight = 17,
            Foreground = UiTheme.S(UiTheme.Muted),
            TextAlignment = TextAlignment.Center,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 10, 0, 0)
        };
        emptyStack.Children.Add(_dmEmptyHint);
        _dmEmptyState = new Border
        {
            Background = UiTheme.S(UiTheme.Main, 220),
            Child = emptyStack
        };
        area.Children.Add(_dmEmptyState);
        Grid.SetRow(area, 1);
        root.Children.Add(area);

        var composerShell = new Border
        {
            Background = UiTheme.S(UiTheme.Main),
            BorderBrush = UiTheme.S(UiTheme.Stroke),
            BorderThickness = new Thickness(0, 1, 0, 0),
            Padding = new Thickness(18, 10, 18, 12)
        };
        var composerGrid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        _dmInput = new TextBox
        {
            Watermark = "Написать личное сообщение",
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            MinHeight = 44,
            MaxHeight = 120,
            FontFamily = UiTheme.Font,
            FontSize = 13,
            Background = UiTheme.S(UiTheme.SurfaceLight),
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(9),
            Padding = new Thickness(12, 12),
            Foreground = UiTheme.S(UiTheme.Text),
            CaretBrush = UiTheme.S(UiTheme.Cyan),
            SelectionBrush = UiTheme.S(UiTheme.Cyan, 110)
        };
        _dmInput.AddHandler(InputElement.KeyDownEvent, (_, e) =>
        {
            var key = (KeyEventArgs)e;
            if (key.Key != Key.Enter || key.KeyModifiers.HasFlag(KeyModifiers.Shift)) return;
            key.Handled = true;
            _ = SendDmFromComposerAsync();
        }, RoutingStrategies.Tunnel);
        composerGrid.Children.Add(_dmInput);

        _dmComposerButton = new Button
        {
            Width = 44,
            Height = 44,
            Margin = new Thickness(8, 0, 0, 0),
            CornerRadius = new CornerRadius(9),
            BorderThickness = new Thickness(0),
            Background = UiTheme.S(UiTheme.Cyan),
            Cursor = new Cursor(StandardCursorType.Hand),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            Content = LineIcon("M22 2 11 13M22 2l-7 20-4-9-9-4 20-7Z", 18, UiTheme.S(Colors.White))
        };
        ToolTip.SetTip(_dmComposerButton, "Отправить (Enter), новая строка — Shift+Enter");
        _dmComposerButton.Click += (_, _) => _ = SendDmFromComposerAsync();
        Grid.SetColumn(_dmComposerButton, 1);
        composerGrid.Children.Add(_dmComposerButton);
        composerShell.Child = composerGrid;
        Grid.SetRow(composerShell, 2);
        root.Children.Add(composerShell);

        RefreshDmView();
        return root;
    }

    private async Task SendDmFromComposerAsync()
    {
        if (_dmInput is null) return;
        string text = _dmInput.Text ?? "";
        if (string.IsNullOrWhiteSpace(text)) return;
        _dmInput.Text = "";
        await _vm.SendDmAsync(text, null);
    }

    private void RefreshDmView()
    {
        if (_dmHeaderTitle is null || _dmHeaderSubtitle is null) return;

        var dm = _vm.CurrentDm;
        if (_dmAvatarHost is not null)
            _dmAvatarHost.Content = UiTheme.Avatar(dm?.DisplayName ?? "?", 36);
        _dmHeaderTitle.Text = dm?.DisplayName ?? "Личный диалог";
        _dmHeaderSubtitle.Text = dm is null
            ? "Выберите человека в списке слева"
            : $"{dm.PresenceLabel} · @{dm.PeerUsername}";

        bool empty = dm is null || _vm.DmMessages.Count == 0;
        if (_dmEmptyState is not null) _dmEmptyState.IsVisible = empty;
        if (_dmEmptyHint is not null)
        {
            _dmEmptyHint.Text = dm is null
                ? "Выберите человека слева или откройте друга из списка."
                : $"Это начало личного диалога с {dm.DisplayName}. Сообщения видят только вы двое.";
        }
        if (_dmInput is not null)
        {
            _dmInput.Watermark = dm is null ? "Написать личное сообщение" : $"Написать {dm.DisplayName}";
            _dmInput.IsEnabled = dm is not null && !string.IsNullOrWhiteSpace(_vm.CurrentDmId);
        }
        if (_dmComposerButton is not null)
            _dmComposerButton.IsEnabled = dm is not null && !string.IsNullOrWhiteSpace(_vm.CurrentDmId);

        if (!empty)
        {
            Dispatcher.UIThread.Post(() => _dmScroll?.ScrollToEnd(), DispatcherPriority.Loaded);
        }
    }

    private Control BuildFriendsPanel()
    {
        var root = new Grid
        {
            RowDefinitions = new RowDefinitions("Auto,Auto,*"),
            Background = UiTheme.S(UiTheme.Main)
        };

        var head = new Border
        {
            Background = UiTheme.S(UiTheme.Main),
            BorderBrush = UiTheme.S(UiTheme.Stroke),
            BorderThickness = new Thickness(0, 0, 0, 1),
            Padding = new Thickness(22, 14, 18, 12)
        };
        var headGrid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        var titles = new StackPanel();
        titles.Children.Add(new TextBlock
        {
            Text = "Друзья и личные сообщения",
            FontFamily = UiTheme.Font,
            FontSize = 20,
            FontWeight = FontWeight.Bold,
            Foreground = UiTheme.S(UiTheme.Text)
        });
        titles.Children.Add(new TextBlock
        {
            Text = "Личные диалоги с людьми — отдельно от пространств и каналов.",
            FontFamily = UiTheme.Font,
            FontSize = 11,
            Foreground = UiTheme.S(UiTheme.Muted),
            Margin = new Thickness(0, 3, 0, 0)
        });
        headGrid.Children.Add(titles);

        var back = SecondaryButton("Вернуться в чат", 34);
        back.VerticalAlignment = VerticalAlignment.Center;
        back.Click += (_, _) => SetViewMode(false);
        Grid.SetColumn(back, 1);
        headGrid.Children.Add(back);
        head.Child = headGrid;
        root.Children.Add(head);

        var search = MakeTextBox("Поиск по друзьям и личным сообщениям");
        search.Height = 40;
        search.FontSize = 12;
        search.Padding = new Thickness(12, 0);
        search.Margin = new Thickness(22, 14, 22, 10);
        search.Text = _friendsFilter;
        search.TextChanged += (_, _) =>
        {
            _friendsFilter = search.Text ?? "";
            RefreshFriendsHome();
        };
        Grid.SetRow(search, 1);
        root.Children.Add(search);
        _friendsSearchBox = search;

        var listHost = new StackPanel { Margin = new Thickness(22, 0, 22, 24) };
        var scroll = new ScrollViewer
        {
            Content = listHost,
            VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled
        };
        Grid.SetRow(scroll, 2);
        root.Children.Add(scroll);
        _friendsListHost = listHost;

        RefreshFriendsHome();
        return root;
    }

    private void RefreshFriendsHome()
    {
        if (_friendsListHost is null) return;

        var list = _friendsListHost;
        list.Children.Clear();

        string filter = _friendsFilter.Trim();
        bool Matches(string value) =>
            filter.Length == 0 || value.Contains(filter, StringComparison.OrdinalIgnoreCase);

        var conversations = _vm.DmConversations
            .Where(item => Matches(item.DisplayName) || Matches(item.PeerUsername) || Matches(item.LastPreview))
            .ToList();

        list.Children.Add(MemberSectionLabel($"ЛИЧНЫЕ ДИАЛОГИ — {conversations.Count}"));
        if (conversations.Count == 0)
        {
            list.Children.Add(FriendsEmptyCard(filter.Length == 0
                ? "Личных диалогов пока нет. Выберите человека ниже и напишите первым — переписка не видна в пространствах."
                : $"По запросу «{filter}» личных диалогов не найдено."));
        }
        else
        {
            foreach (var conversation in conversations)
            {
                var captured = conversation;
                list.Children.Add(FriendChatRow(
                    captured.Initials,
                    captured.DisplayName,
                    $"{captured.PresenceLabel} · {captured.LastPreview}",
                    () =>
                    {
                        _vm.OpenDmById(captured.Id);
                        SetMainView(MainView.Direct);
                    }));
            }
        }

        var online = _vm.OnlineUsers
            .Where(user => Matches(user.Name) || Matches(user.Username))
            .ToList();
        var offline = _vm.OfflineUsers
            .Where(user => Matches(user.Name) || Matches(user.Username))
            .ToList();

        list.Children.Add(MemberSectionLabel($"ДРУЗЬЯ В СЕТИ — {online.Count}"));
        if (online.Count == 0)
            list.Children.Add(FriendsEmptyCard("Сейчас никого нет в сети. Список обновится автоматически."));
        else
            foreach (var user in online)
                list.Children.Add(BuildMemberRow(user, false));

        if (offline.Count > 0)
        {
            list.Children.Add(MemberSectionLabel($"НЕ В СЕТИ — {offline.Count}"));
            foreach (var user in offline)
                list.Children.Add(BuildMemberRow(user, true));
        }

        RefreshPersonalSidebar();
    }

    private static Border FriendsEmptyCard(string text) => new()
    {
        Background = UiTheme.S(UiTheme.Panel),
        BorderBrush = UiTheme.S(UiTheme.Stroke),
        BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(8),
        Padding = new Thickness(14, 12),
        Margin = new Thickness(0, 2, 0, 6),
        Child = new TextBlock
        {
            Text = text,
            FontFamily = UiTheme.Font,
            FontSize = 11,
            LineHeight = 17,
            Foreground = UiTheme.S(UiTheme.Muted),
            TextWrapping = TextWrapping.Wrap
        }
    };

    private Control FriendChatRow(string glyph, string title, string subtitle, Action click)
    {
        var row = new Button
        {
            Height = 52,
            Padding = new Thickness(8, 0),
            Margin = new Thickness(0, 1),
            Background = UiTheme.S(0, 0, 0, 0),
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(8),
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Center,
            Cursor = new Cursor(StandardCursorType.Hand)
        };
        var content = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };
        content.Children.Add(new Border
        {
            Width = 34,
            Height = 34,
            CornerRadius = new CornerRadius(10),
            Background = UiTheme.S(UiTheme.Panel),
            BorderBrush = UiTheme.S(UiTheme.Stroke),
            BorderThickness = new Thickness(1),
            Child = new TextBlock
            {
                Text = glyph,
                FontFamily = UiTheme.Font,
                FontSize = 15,
                FontWeight = FontWeight.SemiBold,
                Foreground = UiTheme.S(UiTheme.Violet),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }
        });
        var info = new StackPanel
        {
            Margin = new Thickness(10, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
        info.Children.Add(new TextBlock
        {
            Text = title,
            FontFamily = UiTheme.Font,
            FontSize = 12.5,
            FontWeight = FontWeight.SemiBold,
            Foreground = UiTheme.S(UiTheme.Text),
            TextTrimming = TextTrimming.CharacterEllipsis
        });
        info.Children.Add(new TextBlock
        {
            Text = subtitle,
            FontFamily = UiTheme.Font,
            FontSize = 10,
            Foreground = UiTheme.S(UiTheme.Muted),
            TextTrimming = TextTrimming.CharacterEllipsis,
            Margin = new Thickness(0, 2, 0, 0)
        });
        Grid.SetColumn(info, 1);
        content.Children.Add(info);
        content.Children.Add(LineIcon("m9 6 6 6-6 6", 14, UiTheme.S(UiTheme.Faint)));
        Grid.SetColumn(content.Children[2], 2);

        row.Content = content;
        row.Click += (_, _) => click();
        row.PointerEntered += (_, _) => row.Background = UiTheme.S(UiTheme.Panel);
        row.PointerExited += (_, _) => row.Background = UiTheme.S(0, 0, 0, 0);
        return row;
    }

    private Control BuildTaskDetails()
    {
        var task = SelectedTask;
        if (task is null)
        {
            var empty = new StackPanel { Margin = new Thickness(18, 22, 18, 18) };
            empty.Children.Add(LineIcon("M9 3H5a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h10a2 2 0 0 0 2-2V9ZM9 3v6h6", 28, UiTheme.S(UiTheme.Faint)));
            empty.Children.Add(new TextBlock
            {
                Text = "Задача не выбрана",
                FontFamily = UiTheme.Font,
                FontSize = 13,
                FontWeight = FontWeight.SemiBold,
                Foreground = UiTheme.S(UiTheme.Text),
                Margin = new Thickness(0, 12, 0, 0)
            });
            empty.Children.Add(new TextBlock
            {
                Text = "Выберите карточку на доске, чтобы увидеть описание, чек-лист, комментарии и историю изменений.",
                FontFamily = UiTheme.Font,
                FontSize = 10.5,
                LineHeight = 16,
                Foreground = UiTheme.S(UiTheme.Muted),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 6, 0, 14)
            });
            var create = PrimaryButton("＋ Новая задача", 36);
            create.Click += async (_, _) => await ShowTaskEditor(null, TaskStatus.Backlog, "", "");
            empty.Children.Add(create);
            return empty;
        }

        var stack = new StackPanel { Margin = new Thickness(14, 14, 14, 22) };

        var head = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto") };
        var headText = new StackPanel();
        headText.Children.Add(new TextBlock
        {
            Text = "ДЕТАЛИ ЗАДАЧИ",
            FontFamily = UiTheme.Font,
            FontSize = 9,
            FontWeight = FontWeight.SemiBold,
            Foreground = UiTheme.S(UiTheme.Faint)
        });
        headText.Children.Add(new TextBlock
        {
            Text = task.Id,
            FontFamily = UiTheme.MonoFont,
            FontSize = 12,
            Foreground = UiTheme.S(UiTheme.Violet),
            Margin = new Thickness(0, 2, 0, 0)
        });
        head.Children.Add(headText);

        var edit = IconButton("M12 20h9M16.5 3.5a2.1 2.1 0 0 1 3 3L7 19l-4 1 1-4Z", 14, "Редактировать задачу");
        edit.Width = 28;
        edit.Height = 28;
        edit.Click += async (_, _) => await ShowTaskEditor(task, task.Status, task.Title, task.Description);
        Grid.SetColumn(edit, 1);
        head.Children.Add(edit);

        var delete = IconButton("M6 7h12M9 7V4h6v3M8 7l1 13h6l1-13", 14, "Удалить задачу");
        delete.Width = 28;
        delete.Height = 28;
        delete.Margin = new Thickness(4, 0, 0, 0);
        delete.Foreground = UiTheme.S(UiTheme.Error);
        delete.Click += (_, _) =>
        {
            _board.DeleteTask(task, Actor);
            _selectedTaskId = null;
            RenderSprint();
            RenderBoard();
            RenderContext();
            UpdateHeader();
            Toast($"Задача {task.Id} удалена");
        };
        Grid.SetColumn(delete, 2);
        head.Children.Add(delete);
        stack.Children.Add(head);

        stack.Children.Add(new TextBlock
        {
            Text = task.Title,
            FontFamily = UiTheme.Font,
            FontSize = 17,
            FontWeight = FontWeight.Bold,
            Foreground = UiTheme.S(UiTheme.Text),
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 10, 0, 0)
        });

        var chips = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Margin = new Thickness(0, 9, 0, 0)
        };
        chips.Children.Add(Chip(
            "● " + task.PriorityLabel,
            task.PriorityColor,
            UiTheme.S(Color.FromArgb(48, task.PriorityColor.R, task.PriorityColor.G, task.PriorityColor.B))));
        chips.Children.Add(Chip(
            "● " + task.StatusLabel,
            StatusColor(task.Status),
            UiTheme.S(UiTheme.Rail)));
        stack.Children.Add(chips);

        stack.Children.Add(new Border
        {
            Height = 1,
            Background = UiTheme.S(UiTheme.Stroke),
            Margin = new Thickness(0, 12, 0, 12)
        });

        stack.Children.Add(DetailRow("Исполнитель", task.HasAssignee ? task.Assignee : "не назначен"));
        stack.Children.Add(DetailRow("Дедлайн", task.IsOverdue ? "⚠ " + task.DeadlineLabel : task.DeadlineLabel,
            task.IsOverdue ? UiTheme.Error : UiTheme.Text));
        stack.Children.Add(DetailRow("Чек-лист", task.ChecklistLabel));

        if (!string.IsNullOrWhiteSpace(task.Description))
        {
            stack.Children.Add(SectionLabel("ОПИСАНИЕ", 14));
            stack.Children.Add(new Border
            {
                Background = UiTheme.S(UiTheme.Rail),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(10, 8),
                Child = new TextBlock
                {
                    Text = task.Description,
                    FontFamily = UiTheme.Font,
                    FontSize = 11,
                    LineHeight = 17,
                    Foreground = UiTheme.S(UiTheme.Text),
                    TextWrapping = TextWrapping.Wrap
                }
            });
        }

        if (task.Checklist.Count > 0)
        {
            var section = new Grid
            {
                ColumnDefinitions = new ColumnDefinitions("*,Auto"),
                Margin = new Thickness(0, 14, 0, 0)
            };
            section.Children.Add(SectionLabel("ЧЕК-ЛИСТ"));
            var counter = new TextBlock
            {
                Text = task.ChecklistLabel,
                FontFamily = UiTheme.Font,
                FontSize = 9,
                Foreground = UiTheme.S(UiTheme.Faint),
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(counter, 1);
            section.Children.Add(counter);
            stack.Children.Add(section);

            stack.Children.Add(new Border
            {
                Height = 5,
                Background = UiTheme.S(UiTheme.Rail),
                CornerRadius = new CornerRadius(3),
                Margin = new Thickness(0, 6, 0, 4),
                Child = new Border
                {
                    Width = Math.Clamp(252 * task.ChecklistProgress, 0, 252),
                    Height = 5,
                    Background = UiTheme.S(UiTheme.Cyan),
                    CornerRadius = new CornerRadius(3),
                    HorizontalAlignment = HorizontalAlignment.Left
                }
            });

            foreach (var item in task.Checklist)
            {
                var check = new CheckBox
                {
                    IsChecked = item.IsDone,
                    Content = new TextBlock
                    {
                        Text = item.Title,
                        FontFamily = UiTheme.Font,
                        FontSize = 10.5,
                        Foreground = UiTheme.S(item.IsDone ? UiTheme.Muted : UiTheme.Text),
                        TextDecorations = item.IsDone ? TextDecorations.Strikethrough : null,
                        TextWrapping = TextWrapping.Wrap
                    },
                    Margin = new Thickness(0, 2, 0, 0),
                    Padding = new Thickness(4, 2)
                };
                var captured = item;
                check.Click += (_, _) =>
                {
                    captured.IsDone = check.IsChecked == true;
                    _board.NotifyChanged();
                };
                stack.Children.Add(check);
            }
        }

        var commentsHeader = SectionLabel("КОММЕНТАРИИ", 16);
        stack.Children.Add(commentsHeader);

        if (task.Comments.Count == 0)
        {
            stack.Children.Add(new TextBlock
            {
                Text = "Пока тихо. Напишите первый комментарий.",
                FontFamily = UiTheme.Font,
                FontSize = 10,
                Foreground = UiTheme.S(UiTheme.Faint),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 6)
            });
        }
        else
        {
            foreach (var comment in task.Comments)
            {
                var commentRow = new Grid
                {
                    ColumnDefinitions = new ColumnDefinitions("Auto,*"),
                    Margin = new Thickness(0, 0, 0, 9)
                };
                commentRow.Children.Add(UiTheme.Avatar(comment.Author, 24));
                var body = new StackPanel { Margin = new Thickness(8, 0, 0, 0) };
                var meta = new StackPanel { Orientation = Orientation.Horizontal };
                meta.Children.Add(new TextBlock
                {
                    Text = comment.Author,
                    FontFamily = UiTheme.Font,
                    FontSize = 10.5,
                    FontWeight = FontWeight.SemiBold,
                    Foreground = UiTheme.S(UiTheme.Text)
                });
                meta.Children.Add(new TextBlock
                {
                    Text = comment.TimeLabel,
                    FontFamily = UiTheme.Font,
                    FontSize = 8.5,
                    Foreground = UiTheme.S(UiTheme.Faint),
                    Margin = new Thickness(6, 1, 0, 0)
                });
                body.Children.Add(meta);
                body.Children.Add(new TextBlock
                {
                    Text = comment.Text,
                    FontFamily = UiTheme.Font,
                    FontSize = 10.5,
                    LineHeight = 15,
                    Foreground = UiTheme.S(UiTheme.Muted),
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 2, 0, 0)
                });
                Grid.SetColumn(body, 1);
                commentRow.Children.Add(body);
                stack.Children.Add(commentRow);
            }
        }

        var commentBox = new TextBox
        {
            Watermark = "Комментарий к задаче…",
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            MinHeight = 58,
            MaxHeight = 110,
            FontFamily = UiTheme.Font,
            FontSize = 11,
            Background = UiTheme.S(UiTheme.Rail),
            BorderBrush = UiTheme.S(UiTheme.Stroke),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(10, 8),
            Foreground = UiTheme.S(UiTheme.Text),
            CaretBrush = UiTheme.S(UiTheme.Violet)
        };
        stack.Children.Add(commentBox);

        var sendComment = SecondaryButton("Отправить", 30);
        sendComment.HorizontalAlignment = HorizontalAlignment.Right;
        sendComment.Margin = new Thickness(0, 6, 0, 0);
        sendComment.Click += (_, _) =>
        {
            _board.AddComment(task, Actor, commentBox.Text ?? "");
            commentBox.Text = "";
        };
        stack.Children.Add(sendComment);

        stack.Children.Add(SectionLabel("ИСТОРИЯ", 16));
        if (task.History.Count == 0)
        {
            stack.Children.Add(new TextBlock
            {
                Text = "История появится после изменений.",
                FontFamily = UiTheme.Font,
                FontSize = 10,
                Foreground = UiTheme.S(UiTheme.Faint)
            });
        }
        else
        {
            foreach (var entry in task.History.OrderByDescending(entry => entry.CreatedAt))
            {
                var history = new StackPanel { Margin = new Thickness(0, 0, 0, 8) };
                history.Children.Add(new TextBlock
                {
                    Text = $"{entry.Actor} {entry.Action}",
                    FontFamily = UiTheme.Font,
                    FontSize = 9.5,
                    LineHeight = 14,
                    Foreground = UiTheme.S(UiTheme.Muted),
                    TextWrapping = TextWrapping.Wrap
                });
                history.Children.Add(new TextBlock
                {
                    Text = entry.TimeLabel,
                    FontFamily = UiTheme.Font,
                    FontSize = 8.5,
                    Foreground = UiTheme.S(UiTheme.Faint),
                    Margin = new Thickness(0, 1, 0, 0)
                });
                stack.Children.Add(history);
            }
        }

        var actions = new StackPanel { Margin = new Thickness(0, 12, 0, 0) };
        if (!task.HasAssignee)
        {
            var take = PrimaryButton("Взять в работу", 36);
            take.Click += (_, _) =>
            {
                _board.TakeTask(task, Actor);
                Toast($"Задача {task.Id} назначена на вас");
            };
            actions.Children.Add(take);
        }

        var openEditor = SecondaryButton("Редактировать", 34);
        openEditor.Margin = new Thickness(0, 6, 0, 0);
        openEditor.Click += async (_, _) => await ShowTaskEditor(task, task.Status, task.Title, task.Description);
        actions.Children.Add(openEditor);
        stack.Children.Add(actions);

        return stack;
    }

    private static Control Chip(string text, Color foreground, IBrush background) => new Border
    {
        Background = background,
        CornerRadius = new CornerRadius(999),
        Padding = new Thickness(8, 3),
        Margin = new Thickness(0, 0, 6, 0),
        Child = new TextBlock
        {
            Text = text,
            FontFamily = UiTheme.Font,
            FontSize = 8.5,
            FontWeight = FontWeight.SemiBold,
            Foreground = UiTheme.S(foreground)
        }
    };

    private static Control DetailRow(string label, string value, Color? valueColor = null) => new Grid
    {
        ColumnDefinitions = new ColumnDefinitions("*,Auto"),
        Margin = new Thickness(0, 0, 0, 7),
        Children =
        {
            new TextBlock
            {
                Text = label,
                FontFamily = UiTheme.Font,
                FontSize = 10,
                Foreground = UiTheme.S(UiTheme.Faint)
            },
            new TextBlock
            {
                Text = value,
                FontFamily = UiTheme.Font,
                FontSize = 10,
                FontWeight = FontWeight.SemiBold,
                Foreground = UiTheme.S(valueColor ?? UiTheme.Text)
            }
        }
    };

    private static TextBlock SectionLabel(string text, double top = 0) => new()
    {
        Text = text,
        FontFamily = UiTheme.Font,
        FontSize = 9,
        FontWeight = FontWeight.SemiBold,
        Foreground = UiTheme.S(UiTheme.Faint),
        Margin = new Thickness(0, top, 0, 7)
    };

    private void SelectTask(TaskCard task)
    {
        _selectedTaskId = task.Id;
        RenderBoard();
        RenderContext();
    }

    private void SetViewMode(bool tasks) => SetMainView(tasks ? MainView.Tasks : MainView.Chat);

    private enum MainView
    {
        Chat,
        Tasks,
        Friends,
        Direct
    }

    private void SetMainView(MainView view)
    {
        _tasksMode = view == MainView.Tasks;
        _friendsMode = view == MainView.Friends;
        _dmMode = view == MainView.Direct;
        if (_tasksPanel is not null) _tasksPanel.IsVisible = _tasksMode;
        if (_chatPanel is not null) _chatPanel.IsVisible = view == MainView.Chat;
        if (_friendsPanel is not null) _friendsPanel.IsVisible = _friendsMode;
        if (_dmPanel is not null) _dmPanel.IsVisible = _dmMode;

        // В личных разделах верхняя шапка приложения скрывается: у страницы
        // друзей и у диалога есть собственные заголовки без серверного контекста.
        bool personalArea = _friendsMode || _dmMode;
        if (_mainHeader is not null) _mainHeader.IsVisible = !personalArea;
        if (_mainArea is not null)
            _mainArea.RowDefinitions[0].Height = personalArea ? new GridLength(0) : new GridLength(58);

        // В обычном пространстве справа показываем участников сервера,
        // а в личных разделах — друзей и собеседников.
        _contextMode = _friendsMode || _dmMode ? ContextMode.Friends : ContextMode.Members;
        UpdateHeader();
        UpdateSidebarMode();
        RenderContext();
        if (_friendsMode) RefreshFriendsHome();
        if (_dmMode) RefreshDmView();
    }

    private void ShowFriendsHome() => SetMainView(MainView.Friends);

    /// <summary>Переключает левую панель между каналами пространства и личными сообщениями.</summary>
    private void UpdateSidebarMode()
    {
        bool personal = _friendsMode || _dmMode;
        if (_serverTitle is not null)
            _serverTitle.Text = personal ? "Личные сообщения" : _vm.CurrentWorkspaceName;
        if (_chatStatus is not null)
            _chatStatus.Text = personal ? _vm.OnlineLabel : _vm.StatusText;
        if (_sidebarHost is not null)
            _sidebarHost.Content = personal ? _personalSidebar : _teamChannels;
        if (personal) RefreshPersonalSidebar();
    }

    private void UpdateHeader()
    {
        if (_channelTitle is null || _channelGlyph is null) return;

        if (_dmMode)
        {
            var dm = _vm.CurrentDm;
            _channelGlyph.Text = "@";
            _channelGlyph.Foreground = UiTheme.S(UiTheme.Cyan);
            _channelTitle.Text = dm?.DisplayName ?? "Личный диалог";
            _channelTopic.Text = dm is null
                ? "Выберите человека, чтобы начать личную переписку"
                : $"{dm.PresenceLabel} · только вы двое";
        }
        else if (_friendsMode)
        {
            _channelGlyph.Text = "◎";
            _channelGlyph.Foreground = UiTheme.S(UiTheme.Cyan);
            _channelTitle.Text = "Друзья и личные сообщения";
            _channelTopic.Text = "Люди, присутствие и личные диалоги вне пространств";
        }
        else if (_tasksMode)
        {
            _channelGlyph.Text = "▦";
            _channelGlyph.Foreground = UiTheme.S(UiTheme.Cyan);
            _channelTitle.Text = _board.Sprint?.Name ?? "Скрам-доска";
            _channelTopic.Text = _board.Sprint is null
                ? "Создайте спринт и ведите задачи команды"
                : $"{_board.Sprint.Goal} · {_board.DoneCount} из {_board.TotalCount} готово";
        }
        else
        {
            _channelGlyph.Text = "#";
            _channelGlyph.Foreground = UiTheme.S(UiTheme.Violet);
            _channelTitle.Text = _vm.CurrentChannel;
            var channel = _vm.Channels.FirstOrDefault(item =>
                item.Name.Equals(_vm.CurrentChannel, StringComparison.OrdinalIgnoreCase));
            _channelTopic.Text = string.IsNullOrWhiteSpace(channel?.Description)
                ? "Общаемся, делимся новостями и помогаем друг другу"
                : channel!.Description;
            if (_messageInput is not null)
                _messageInput.Watermark = $"Написать в #{_vm.CurrentChannel}";
        }

        if (_tabTasks is not null) StyleViewTab(_tabTasks, _tasksMode);
        if (_taskBadge is not null) _taskBadge.Text = _board.TotalCount.ToString();
        if (_homeButton is not null)
        {
            _homeButton.BorderThickness = new Thickness(_friendsMode || _dmMode ? 2 : 0);
            _homeButton.BorderBrush = UiTheme.S(UiTheme.Cyan);
        }
        UpdateEmptyChatState();
    }

    private void UpdateEmptyChatState()
    {
        if (_emptyChatState is null) return;
        _emptyChatState.IsVisible = _vm.IsAuthenticated && !_tasksMode && !_friendsMode && !_dmMode &&
                                    _vm.Messages.Count == 0;
        if (_emptyChatHint is not null && !string.IsNullOrWhiteSpace(_vm.CurrentChannel))
            _emptyChatHint.Text = $"Напишите первое сообщение в #{_vm.CurrentChannel}.";
    }

    // ------------------------------------------------------------------ Состояние и окна

    private void RefreshUi()
    {
        if (_authView is null || _chatView is null) return;

        bool authenticated = _vm.IsAuthenticated;
        _authView.IsVisible = !authenticated;
        _chatView.IsVisible = authenticated;

        if ((!authenticated || !_vm.IsAdmin) && _adminConsoleWindow is not null)
        {
            _adminConsoleWindow.Close();
            _adminConsoleWindow = null;
        }

        if ((!authenticated || !_vm.IsAdmin) && _channelConstructorWindow is not null)
        {
            _channelConstructorWindow.Close();
            _channelConstructorWindow = null;
        }

        if (!authenticated)
        {
            CloseProfileWindows();
            if (_helpWindow is not null)
            {
                _helpWindow.Close();
                _helpWindow = null;
            }

            _authError.Text = _vm.ErrorText;
            _authActionText.Text = _vm.IsBusy
                ? "Подключение…"
                : (_registerMode ? "Создать аккаунт" : "Войти");
            _authAction.IsEnabled = !_vm.IsBusy;
            return;
        }

        if (_helpWindow is not null) _helpWindow.RefreshAccess();

        _loginField.Text = "";
        _passwordField.Text = "";
        _onlineCount.Text = _vm.OnlineLabel;
        if (_onlineHeader is not null) _onlineHeader.Text = _vm.OnlineLabel;
        _currentUserName.Text = _vm.CurrentDisplayName;
        UpdateSidebarMode();
        _currentUserRole.Text = string.IsNullOrWhiteSpace(_vm.OwnProfile?.Role)
            ? (_vm.IsAdmin ? "Администратор" : "Участник")
            : (_vm.OwnProfile!.Role == "Admin" ? "Администратор" : "Участник");
        _meAvatarHost.Content = _vm.OwnProfile is not null
            ? UiTheme.Avatar(_vm.OwnProfile, 32)
            : UiTheme.Avatar(_vm.CurrentUser, 32);
        _statusDot.Foreground = UiTheme.S(_vm.SelfPresence switch
        {
            UserPresence.DoNotDisturb => UiTheme.Error,
            UserPresence.Offline => UiTheme.Faint,
            _ => _vm.StatusText.Contains("Подключено", StringComparison.OrdinalIgnoreCase)
                ? UiTheme.Cyan
                : UiTheme.Error
        });

        var stale = _channelButtons.Keys
            .Where(key => !_vm.Channels.Any(channel =>
                channel.Name.Equals(key, StringComparison.OrdinalIgnoreCase)))
            .ToList();
        foreach (string key in stale) _channelButtons.Remove(key);

        foreach (var pair in _channelButtons)
        {
            bool active = pair.Key.Equals(_vm.CurrentChannel, StringComparison.OrdinalIgnoreCase);
            pair.Value.Background = active
                ? UiTheme.S(UiTheme.Selection)
                : UiTheme.S(0, 0, 0, 0);
            pair.Value.BorderBrush = active ? UiTheme.S(UiTheme.Violet) : UiTheme.S(0, 0, 0, 0);
            pair.Value.BorderThickness = active ? new Thickness(3, 0, 0, 0) : new Thickness(0);
            if (pair.Value.Content is Grid grid && grid.Children.Count > 1 &&
                grid.Children[0] is TextBlock glyph && grid.Children[1] is TextBlock label)
            {
                glyph.Foreground = UiTheme.S(active ? UiTheme.Violet : UiTheme.Faint);
                label.Foreground = UiTheme.S(active ? UiTheme.Text : UiTheme.Muted);
                label.FontWeight = active ? FontWeight.SemiBold : FontWeight.Normal;
            }
        }

        UpdateHeader();
        if (_friendsMode) RefreshFriendsHome();
        else if (_dmMode) RefreshDmView();
        else if (!_tasksMode) RenderContext();

        if (!string.IsNullOrEmpty(_vm.ErrorText) && _vm.ErrorText != _lastError)
        {
            _lastError = _vm.ErrorText;
            Toast(_vm.ErrorText);
        }
    }

    private void Toast(string text)
    {
        if (_toast is null || _toastText is null) return;
        _toastText.Text = text;
        _toast.IsVisible = true;
        _toastTimer.Stop();
        _toastTimer.Start();
    }

    private void OpenAdminConsole()
    {
        if (!_vm.IsAuthenticated || !_vm.IsAdmin)
        {
            AppLog.Warn("admin", "Admin console access denied");
            return;
        }

        if (_adminConsoleWindow is null)
        {
            _adminConsoleWindow = new AdminConsoleWindow(_vm);
            _adminConsoleWindow.Closed += (_, _) => _adminConsoleWindow = null;
        }

        if (!_adminConsoleWindow.IsVisible) _adminConsoleWindow.Show(this);
        else _adminConsoleWindow.Activate();
    }

    private void OpenCommandHelp()
    {
        if (!_vm.IsAuthenticated) return;

        if (_helpWindow is null)
        {
            _helpWindow = new CommandHelpWindow(_vm);
            _helpWindow.Closed += (_, _) => _helpWindow = null;
        }

        if (!_helpWindow.IsVisible) _helpWindow.Show(this);
        else _helpWindow.Activate();
    }

    private void OpenMyProfile()
    {
        if (!_vm.IsAuthenticated) return;
        _pendingProfile = null;
        OpenProfileWindow(_vm.OwnProfile ?? _vm.CreateFallbackProfile());
        _vm.RequestProfile();
    }

    private void OpenUserProfile(string username)
    {
        if (!_vm.IsAuthenticated || string.IsNullOrWhiteSpace(username)) return;
        if (string.Equals(username, _vm.CurrentUser, StringComparison.OrdinalIgnoreCase))
        {
            OpenMyProfile();
            return;
        }

        _pendingProfile = username;
        _vm.RequestProfile(username);
    }

    private void OnProfileReceived(UserProfile profile)
    {
        if (profile.IsSelf) UpdateMeCard(profile);
        if (_vm.IsAuthenticated) RefreshUi();

        if (!string.IsNullOrWhiteSpace(_pendingProfile) &&
            string.Equals(profile.Username, _pendingProfile, StringComparison.OrdinalIgnoreCase))
        {
            _pendingProfile = null;
            OpenProfileWindow(profile);
            return;
        }

        if (_profileWindow is not null && _profileWindow.IsVisible &&
            string.Equals(profile.Username, _profileWindowUsername, StringComparison.OrdinalIgnoreCase))
        {
            _profileWindow.UpdateProfile(profile);
        }
    }

    private void OpenProfileWindow(UserProfile profile)
    {
        _profileWindowUsername = profile.Username;

        if (_profileWindow is null || !_profileWindow.IsVisible)
        {
            _profileWindow = new ProfileWindow(profile);
            _profileWindow.EditRequested += (_, _) => OpenProfileEditor();
            _profileWindow.Closed += (_, _) =>
            {
                _profileWindow = null;
                _profileWindowUsername = null;
            };
            _profileWindow.Show(this);
        }
        else
        {
            _profileWindow.UpdateProfile(profile);
            _profileWindow.Activate();
        }
    }

    private void OpenProfileEditor()
    {
        if (!_vm.IsAuthenticated) return;

        if (_profileEditorWindow is not null && _profileEditorWindow.IsVisible)
        {
            _profileEditorWindow.Activate();
            return;
        }

        var profile = _vm.OwnProfile ?? _vm.CreateFallbackProfile();
        _profileEditorWindow = new ProfileEditorWindow(profile, saved => _vm.SaveProfile(saved));
        _profileEditorWindow.Closed += (_, _) => _profileEditorWindow = null;
        _profileEditorWindow.Show(this);
    }

    private void ApplyTheme(AppTheme theme)
    {
        UiTheme.Apply(theme);
        if (Application.Current is { } app) app.RequestedThemeVariant = UiTheme.Variant;
        RequestedThemeVariant = UiTheme.Variant;
        Background = UiTheme.S(UiTheme.Surface);
        RebuildForTheme();
        AppLog.Info("ui", $"Theme changed: {UiTheme.Label(theme)}");
    }

    /// <summary>
    /// Пересобирает интерфейс после смены палитры: кисти задаются при создании
    /// контролов, поэтому одного переключения ThemeVariant недостаточно.
    /// </summary>
    private void RebuildForTheme()
    {
        bool wasFriends = _friendsMode;
        bool wasTasks = _tasksMode;
        bool wasDm = _dmMode;

        Content = BuildRoot();
        _authView.IsVisible = !_vm.IsAuthenticated;
        _chatView.IsVisible = _vm.IsAuthenticated;
        _contextPanel.IsVisible = _membersVisible;
        if (_workspaceGrid.ColumnDefinitions.Count > 3)
            _workspaceGrid.ColumnDefinitions[3].Width = _membersVisible ? new GridLength(304) : new GridLength(0);

        SetMainView(wasDm ? MainView.Direct : wasFriends ? MainView.Friends : wasTasks ? MainView.Tasks : MainView.Chat);
        RenderSprint();
        RenderBoard();
        RefreshUi();
    }

    private void OpenUserSettings(string section = "account")
    {
        if (!_vm.IsAuthenticated) return;

        if (_userSettingsWindow is not null && _userSettingsWindow.IsVisible)
        {
            _userSettingsWindow.Navigate(section);
            return;
        }

        var profile = _vm.OwnProfile ?? _vm.CreateFallbackProfile();
        _userSettingsWindow = new UserSettingsWindow(
            profile,
            _vm.Host,
            _vm.Port,
            _vm.SelfPresence,
            section,
            saved => _vm.SaveProfile(saved),
            (host, port) => _vm.SaveEndpoint(host, port),
            (current, next) => _vm.ChangePassword(current, next),
            presence => _vm.SelfPresence = presence,
            theme =>
            {
                _vm.SaveTheme(theme);
                ApplyTheme(theme);
            },
            () => _ = LogoutAsync());
        _userSettingsWindow.Closed += (_, _) => _userSettingsWindow = null;
        _userSettingsWindow.Show(this);
        AppLog.Info("ui", $"User settings opened: {section}");
    }

    private void OpenServerSettings(string section = "profile")
    {
        if (!_vm.IsAuthenticated)
        {
            Toast("Сначала войдите в аккаунт");
            return;
        }

        if (_serverSettingsWindow is not null && _serverSettingsWindow.IsVisible)
        {
            _serverSettingsWindow.Navigate(section);
            return;
        }

        _serverSettingsWindow = new ServerSettingsWindow(_serverData, section, data =>
        {
            ApplyServerData(data);
            Toast($"Профиль сервера «{_serverData.Name}» обновлён");
        });
        _serverSettingsWindow.Closed += (_, _) => _serverSettingsWindow = null;
        _serverSettingsWindow.Show(this);
        AppLog.Info("server", $"Server settings opened: {section}");
    }

    private void ApplyServerData(ServerSettingsData data)
    {
        _serverData.Name = data.Name;
        _serverData.Tag = data.Tag;
        _serverData.IconText = data.IconText;
        _serverData.IconColor = data.IconColor;
        _serverData.BannerStart = data.BannerStart;
        _serverData.BannerEnd = data.BannerEnd;
        _serverData.Description = data.Description;
        _serverData.Features = new List<string>(data.Features);
        if (_serverTitle is not null) _serverTitle.Text = _serverData.Name;
        AppLog.Info("server", $"Server branding applied: {_serverData.Name} [{_serverData.Tag}]");
    }

    private async Task LogoutAsync()
    {
        await _vm.LogoutAsync();
        if (_hostField is not null) _hostField.Text = _vm.Host;
        if (_portField is not null) _portField.Text = _vm.Port.ToString();
        AppLog.Info("auth", "Logout completed");
    }

    private void OpenChannelConstructor()
    {
        if (!_vm.IsAuthenticated || !_vm.IsAdmin)
        {
            Toast("Создавать каналы может только администратор");
            AppLog.Warn("channels", "Channel constructor denied");
            return;
        }

        if (_channelConstructorWindow is null)
        {
            _channelConstructorWindow = new ChannelConstructorWindow(_vm);
            _channelConstructorWindow.Closed += (_, _) => _channelConstructorWindow = null;
        }

        if (!_channelConstructorWindow.IsVisible) _channelConstructorWindow.Show(this);
        else _channelConstructorWindow.Activate();
    }

    private void UpdateMeCard(UserProfile profile)
    {
        if (_meAvatarHost is null) return;
        _meAvatarHost.Content = UiTheme.Avatar(profile, 32);
        _currentUserName.Text = profile.EffectiveName;
        _currentUserRole.Text = string.IsNullOrWhiteSpace(profile.Role)
            ? (_vm.IsAdmin ? "Администратор" : "Участник")
            : (profile.Role == "Admin" ? "Администратор" : "Участник");
    }

    private void CloseProfileWindows()
    {
        _pendingProfile = null;

        if (_userSettingsWindow is not null)
        {
            _userSettingsWindow.Close();
            _userSettingsWindow = null;
        }

        if (_serverSettingsWindow is not null)
        {
            _serverSettingsWindow.Close();
            _serverSettingsWindow = null;
        }

        if (_profileEditorWindow is not null)
        {
            _profileEditorWindow.Close();
            _profileEditorWindow = null;
        }

        if (_profileWindow is not null)
        {
            _profileWindow.Close();
            _profileWindow = null;
            _profileWindowUsername = null;
        }

        if (_channelConstructorWindow is not null)
        {
            _channelConstructorWindow.Close();
            _channelConstructorWindow = null;
        }
    }

    private void ScheduleAutoScroll()
    {
        if (!_followTail || _scrollScheduled) return;
        _scrollScheduled = true;

        Dispatcher.UIThread.Post(() =>
        {
            if (!_followTail || _messagesScroll is null)
            {
                _scrollScheduled = false;
                return;
            }

            _messagesScroll.ScrollToEnd();
            Dispatcher.UIThread.Post(() =>
            {
                _scrollScheduled = false;
                if (_followTail)
                {
                    _messagesScroll?.ScrollToEnd();
                    SetJumpButtonVisible(false);
                }
            }, DispatcherPriority.ApplicationIdle);
        }, DispatcherPriority.Loaded);
    }

    private void OnMessagesScrollChanged()
    {
        var scroll = _messagesScroll;
        if (scroll is null) return;

        double offset = scroll.Offset.Y;
        double delta = offset - _lastScrollOffset;
        _lastScrollOffset = offset;

        if (delta < -4)
        {
            _followTail = false;
            SetJumpButtonVisible(true);
            return;
        }

        if (scroll.Extent.Height - offset - scroll.Viewport.Height <= 32)
        {
            _followTail = true;
            SetJumpButtonVisible(false);
        }
    }

    private void SetJumpButtonVisible(bool visible)
    {
        if (_jumpToBottomButton is not null && _jumpToBottomButton.IsVisible != visible)
            _jumpToBottomButton.IsVisible = visible;
    }

    private void JumpToBottom()
    {
        _followTail = true;
        _lastScrollOffset = _messagesScroll?.Offset.Y ?? 0;
        SetJumpButtonVisible(false);
        _messagesScroll?.ScrollToEnd();
        Dispatcher.UIThread.Post(() => _messagesScroll?.ScrollToEnd(), DispatcherPriority.ApplicationIdle);
    }

    // ------------------------------------------------------------------ Контролы-помощники

    private static TextBox MakeTextBox(string watermark) => new()
    {
        Watermark = watermark,
        Height = 44,
        FontFamily = UiTheme.Font,
        FontSize = 13,
        Background = UiTheme.S(UiTheme.Rail),
        BorderBrush = UiTheme.S(UiTheme.Stroke),
        BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(8),
        Padding = new Thickness(12, 0),
        Foreground = UiTheme.S(UiTheme.Text),
        CaretBrush = UiTheme.S(UiTheme.Violet),
        SelectionBrush = UiTheme.S(90, UiTheme.Violet.R, UiTheme.Violet.G, UiTheme.Violet.B)
    };

    private static Control Labeled(string label, Control field)
    {
        var stack = new StackPanel();
        stack.Children.Add(new TextBlock
        {
            Text = label,
            FontFamily = UiTheme.Font,
            FontSize = 9.5,
            FontWeight = FontWeight.SemiBold,
            Foreground = UiTheme.S(UiTheme.Muted),
            Margin = new Thickness(0, 0, 0, 6)
        });
        stack.Children.Add(field);
        return stack;
    }

    private static Button AuthTabButton(string text) => new()
    {
        Content = text,
        FontFamily = UiTheme.Font,
        FontSize = 12,
        FontWeight = FontWeight.SemiBold,
        Foreground = UiTheme.S(UiTheme.Muted),
        Background = UiTheme.S(0, 0, 0, 0),
        BorderThickness = new Thickness(0),
        CornerRadius = new CornerRadius(7),
        HorizontalAlignment = HorizontalAlignment.Stretch,
        HorizontalContentAlignment = HorizontalAlignment.Center,
        VerticalContentAlignment = VerticalAlignment.Center,
        Cursor = new Cursor(StandardCursorType.Hand)
    };

    private static Button AccentButton(string text)
    {
        var label = new TextBlock
        {
            Text = text,
            FontFamily = UiTheme.Font,
            FontSize = 13,
            FontWeight = FontWeight.SemiBold,
            Foreground = UiTheme.S(Colors.White)
        };
        var button = new Button
        {
            Content = label,
            Height = 42,
            Background = UiTheme.S(UiTheme.Violet),
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(8),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            Cursor = new Cursor(StandardCursorType.Hand)
        };
        button.PointerEntered += (_, _) => button.Background = UiTheme.S(UiTheme.Blue);
        button.PointerExited += (_, _) => button.Background = UiTheme.S(UiTheme.Violet);
        return button;
    }

    private static Button PrimaryButton(string text, double height = 40)
    {
        var button = new Button
        {
            Content = text,
            Height = height,
            Padding = new Thickness(16, 0),
            FontFamily = UiTheme.Font,
            FontSize = 11.5,
            FontWeight = FontWeight.SemiBold,
            Foreground = UiTheme.S(Colors.White),
            Background = UiTheme.S(UiTheme.Violet),
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(7),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            Cursor = new Cursor(StandardCursorType.Hand)
        };
        button.PointerEntered += (_, _) => button.Background = UiTheme.S(UiTheme.Blue);
        button.PointerExited += (_, _) => button.Background = UiTheme.S(UiTheme.Violet);
        return button;
    }

    private static Button SecondaryButton(string text, double height = 40)
    {
        var button = new Button
        {
            Content = text,
            Height = height,
            Padding = new Thickness(14, 0),
            FontFamily = UiTheme.Font,
            FontSize = 11.5,
            Foreground = UiTheme.S(UiTheme.Text),
            Background = UiTheme.S(UiTheme.Panel),
            BorderBrush = UiTheme.S(UiTheme.Stroke),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(7),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            Cursor = new Cursor(StandardCursorType.Hand)
        };
        button.PointerEntered += (_, _) => button.Background = UiTheme.S(UiTheme.SurfaceLight);
        button.PointerExited += (_, _) => button.Background = UiTheme.S(UiTheme.Panel);
        return button;
    }

    private static Button SimpleButton(string text) => new()
    {
        Content = text,
        Height = 36,
        Padding = new Thickness(12, 0),
        FontFamily = UiTheme.Font,
        FontSize = 11,
        Foreground = UiTheme.S(UiTheme.Text),
        Background = UiTheme.S(UiTheme.Rail),
        BorderBrush = UiTheme.S(UiTheme.Stroke),
        BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(7),
        HorizontalContentAlignment = HorizontalAlignment.Center,
        VerticalContentAlignment = VerticalAlignment.Center,
        Cursor = new Cursor(StandardCursorType.Hand)
    };

    private static Button LinkButton(string text, Color color)
    {
        var button = new Button
        {
            Content = text,
            Padding = new Thickness(5, 2),
            Background = UiTheme.S(0, 0, 0, 0),
            BorderThickness = new Thickness(0),
            FontFamily = UiTheme.Font,
            FontSize = 9.5,
            Foreground = UiTheme.S(color),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            Cursor = new Cursor(StandardCursorType.Hand)
        };
        button.PointerEntered += (_, _) => button.Background = UiTheme.S(40, UiTheme.Text.R, UiTheme.Text.G, UiTheme.Text.B);
        button.PointerExited += (_, _) => button.Background = UiTheme.S(0, 0, 0, 0);
        return button;
    }

    private static Button HeaderChip(string iconPath, string text, string tooltip, Color iconColor)
    {
        var content = new StackPanel { Orientation = Orientation.Horizontal };
        content.Children.Add(LineIcon(iconPath, 15, UiTheme.S(iconColor)));
        content.Children.Add(new TextBlock
        {
            Text = text,
            FontFamily = UiTheme.Font,
            FontSize = 11,
            FontWeight = FontWeight.SemiBold,
            Foreground = UiTheme.S(UiTheme.Text),
            Margin = new Thickness(7, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center
        });

        var button = new Button
        {
            Height = 32,
            Padding = new Thickness(11, 0),
            Margin = new Thickness(0, 0, 6, 0),
            Content = content,
            Background = UiTheme.S(UiTheme.Rail),
            BorderBrush = UiTheme.S(UiTheme.Stroke),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(7),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            Cursor = new Cursor(StandardCursorType.Hand)
        };
        ToolTip.SetTip(button, tooltip);
        button.PointerEntered += (_, _) => button.Background = UiTheme.S(UiTheme.SurfaceLight);
        button.PointerExited += (_, _) => button.Background = UiTheme.S(UiTheme.Rail);
        return button;
    }

    private static Button IconButton(string path, double size, string tooltip)
    {
        var button = new Button
        {
            Width = 32,
            Height = 32,
            Background = UiTheme.S(UiTheme.Rail),
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(7),
            Content = LineIcon(path, size, UiTheme.S(UiTheme.Muted)),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            Cursor = new Cursor(StandardCursorType.Hand)
        };
        ToolTip.SetTip(button, tooltip);
        button.PointerEntered += (_, _) => button.Background = UiTheme.S(UiTheme.SurfaceLight);
        button.PointerExited += (_, _) => button.Background = UiTheme.S(UiTheme.Rail);
        return button;
    }

    private static Button MiniIconButton(string path, string tooltip)
    {
        var button = new Button
        {
            Width = 28,
            Height = 28,
            Margin = new Thickness(1, 0),
            Background = UiTheme.S(0, 0, 0, 0),
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(6),
            Content = LineIcon(path, 15, UiTheme.S(UiTheme.Muted)),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            Cursor = new Cursor(StandardCursorType.Hand)
        };
        ToolTip.SetTip(button, tooltip);
        button.PointerEntered += (_, _) => button.Background = UiTheme.S(UiTheme.SurfaceLight);
        button.PointerExited += (_, _) => button.Background = UiTheme.S(0, 0, 0, 0);
        return button;
    }

    private static Avalonia.Controls.Shapes.Path LineIcon(string data, double size, IBrush brush) => new()
    {
        Data = StreamGeometry.Parse(data),
        Stroke = brush,
        StrokeThickness = 1.8,
        StrokeLineCap = PenLineCap.Round,
        StrokeJoin = PenLineJoin.Round,
        Width = size,
        Height = size,
        Stretch = Stretch.Uniform
    };
}
