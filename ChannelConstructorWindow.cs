using System.Collections.Specialized;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace _18._11._26_client_CrossPlatform;

/// <summary>Окно конструктора каналов: создание, переименование, описание и удаление.</summary>
public sealed class ChannelConstructorWindow : Window
{
    private readonly MainViewModel _vm;
    private readonly DispatcherTimer _statusTimer = new() { Interval = TimeSpan.FromSeconds(3) };

    private readonly StackPanel _channelList;
    private readonly TextBox _nameBox;
    private readonly TextBox _descriptionBox;
    private readonly TextBlock _statusText;
    private readonly TextBlock _currentChannelNote;
    private readonly TextBlock _adminNote;
    private readonly Button _newChannelButton;
    private readonly Button _createButton;
    private readonly Button _saveButton;
    private readonly Button _deleteButton;
    private readonly Button _closeButton;

    private string? _selectedChannelName;
    private bool _deleteArmed;

    public ChannelConstructorWindow(MainViewModel vm)
    {
        _vm = vm;

        Title = "Конструктор каналов · Pulse Chat";
        Width = 840;
        Height = 620;
        MinWidth = 720;
        MinHeight = 520;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        RequestedThemeVariant = UiTheme.Variant;
        Background = UiTheme.WindowBackground();

        _channelList = new StackPanel { Spacing = 6 };

        _nameBox = new TextBox
        {
            Watermark = "новый-канал",
            MaxLength = 32,
            Height = 44,
            FontFamily = UiTheme.Font,
            FontSize = 13,
            Background = UiTheme.S(UiTheme.SurfaceLight),
            BorderBrush = UiTheme.S(UiTheme.Stroke),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(13, 0),
            Foreground = UiTheme.S(UiTheme.Text),
            CaretBrush = UiTheme.S(UiTheme.Violet),
            SelectionBrush = UiTheme.S(UiTheme.Violet, 90)
        };

        _descriptionBox = new TextBox
        {
            Watermark = "Короткое описание канала",
            MaxLength = 120,
            MinHeight = 96,
            MaxHeight = 160,
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            FontFamily = UiTheme.Font,
            FontSize = 13,
            Background = UiTheme.S(UiTheme.SurfaceLight),
            BorderBrush = UiTheme.S(UiTheme.Stroke),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(13, 10),
            Foreground = UiTheme.S(UiTheme.Text),
            CaretBrush = UiTheme.S(UiTheme.Violet),
            SelectionBrush = UiTheme.S(UiTheme.Violet, 90)
        };

        _statusText = new TextBlock
        {
            FontFamily = UiTheme.Font,
            FontSize = 11.5,
            Foreground = UiTheme.S(UiTheme.Muted),
            TextWrapping = TextWrapping.Wrap,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 12, 0)
        };

        _currentChannelNote = new TextBlock
        {
            FontFamily = UiTheme.Font,
            FontSize = 11,
            Foreground = UiTheme.S(UiTheme.Muted),
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 8, 0, 0),
            IsVisible = false
        };

        _adminNote = new TextBlock
        {
            Text = "Управление каналами доступно администраторам.",
            FontFamily = UiTheme.Font,
            FontSize = 11.5,
            Foreground = UiTheme.S(UiTheme.Error),
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 14),
            IsVisible = !_vm.IsAdmin
        };

        _newChannelButton = MakeSecondaryButton("+ Новый канал");
        _newChannelButton.HorizontalAlignment = HorizontalAlignment.Stretch;
        _newChannelButton.Margin = new Thickness(0, 0, 0, 12);
        _newChannelButton.Click += (_, _) => SelectNewChannel();

        _createButton = MakePrimaryButton("Создать канал");
        _createButton.Click += async (_, _) => await CreateChannelAsync();

        _saveButton = MakeSecondaryButton("Сохранить");
        _saveButton.Click += async (_, _) => await SaveChannelAsync();

        _deleteButton = MakeDangerButton("Удалить");
        _deleteButton.Click += async (_, _) => await DeleteChannelAsync();

        _closeButton = MakeSecondaryButton("Готово");
        _closeButton.Click += (_, _) => Close();

        _statusTimer.Tick += (_, _) =>
        {
            _statusText.Text = "";
            _statusText.Foreground = UiTheme.S(UiTheme.Muted);
            _statusTimer.Stop();
        };

        Content = BuildRoot();

        _vm.Channels.CollectionChanged += OnChannelsCollectionChanged;
        Closed += (_, _) =>
        {
            _vm.Channels.CollectionChanged -= OnChannelsCollectionChanged;
            _statusTimer.Stop();
        };

        RefreshChannelList();
        SelectNewChannel();
        ApplyAdminState();
    }

    private Control BuildRoot()
    {
        var root = new Grid { RowDefinitions = new RowDefinitions("Auto,*,Auto") };

        root.Children.Add(BuildHeader());

        var body = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("280,*"),
            Margin = new Thickness(20, 0, 20, 0)
        };
        body.Children.Add(BuildLeftPane());
        var editor = BuildEditorPane();
        Grid.SetColumn(editor, 1);
        body.Children.Add(editor);
        Grid.SetRow(body, 1);
        root.Children.Add(body);

        root.Children.Add(BuildStatusBar());
        return root;
    }

    private Control BuildHeader()
    {
        var header = new Border
        {
            Padding = new Thickness(20, 18),
            Background = UiTheme.S(UiTheme.Rail),
            Child = new StackPanel
            {
                Children =
                {
                    new TextBlock
                    {
                        Text = "КОНСТРУКТОР КАНАЛОВ",
                        FontFamily = UiTheme.MonoFont,
                        FontSize = 15,
                        FontWeight = FontWeight.Bold,
                        Foreground = UiTheme.S(UiTheme.Violet)
                    },
                    new TextBlock
                    {
                        Text = "Создавайте, переименовывайте и оформляйте каналы — как в Discord.",
                        FontFamily = UiTheme.Font,
                        FontSize = 11.5,
                        Foreground = UiTheme.S(UiTheme.Muted),
                        Margin = new Thickness(0, 4, 0, 0),
                        TextWrapping = TextWrapping.Wrap
                    }
                }
            }
        };
        return header;
    }

    private Control BuildLeftPane()
    {
        var panel = new Border
        {
            Background = UiTheme.S(UiTheme.Panel),
            BorderBrush = UiTheme.S(UiTheme.Stroke),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(14),
            Padding = new Thickness(14),
            Margin = new Thickness(0, 16, 14, 16)
        };

        var grid = new Grid { RowDefinitions = new RowDefinitions("Auto,*") };

        var top = new StackPanel();
        top.Children.Add(SectionLabel("КАНАЛЫ"));
        top.Children.Add(_newChannelButton);
        grid.Children.Add(top);

        var scroll = new ScrollViewer
        {
            Content = _channelList,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
        };
        Grid.SetRow(scroll, 1);
        grid.Children.Add(scroll);

        panel.Child = grid;
        return panel;
    }

    private Control BuildEditorPane()
    {
        var panel = new Border
        {
            Background = UiTheme.S(UiTheme.Panel),
            BorderBrush = UiTheme.S(UiTheme.Stroke),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(14),
            Padding = new Thickness(18),
            Margin = new Thickness(0, 16, 0, 16)
        };

        var stack = new StackPanel();
        stack.Children.Add(_adminNote);

        stack.Children.Add(SectionLabel("ИМЯ КАНАЛА"));
        stack.Children.Add(_nameBox);

        stack.Children.Add(new Border { Height = 10 });
        stack.Children.Add(SectionLabel("ОПИСАНИЕ"));
        stack.Children.Add(_descriptionBox);
        stack.Children.Add(_currentChannelNote);

        var actions = new WrapPanel
        {
            Margin = new Thickness(0, 18, 0, 0),
            Orientation = Orientation.Horizontal
        };
        _createButton.Margin = new Thickness(0, 0, 8, 8);
        _saveButton.Margin = new Thickness(0, 0, 8, 8);
        _deleteButton.Margin = new Thickness(0, 0, 8, 8);
        _closeButton.Margin = new Thickness(0, 0, 0, 8);
        actions.Children.Add(_createButton);
        actions.Children.Add(_saveButton);
        actions.Children.Add(_deleteButton);
        actions.Children.Add(_closeButton);
        stack.Children.Add(actions);

        stack.Children.Add(new TextBlock
        {
            Text = "Имя канала при сохранении нормализуется: пробелы заменяются на «-». Канал «общий» нельзя удалить.",
            FontFamily = UiTheme.Font,
            FontSize = 10.5,
            Foreground = UiTheme.S(UiTheme.Muted),
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 6, 0, 0)
        });

        panel.Child = stack;
        return panel;
    }

    private Control BuildStatusBar()
    {
        var bar = new Border
        {
            Padding = new Thickness(20, 12),
            Background = UiTheme.S(UiTheme.Rail),
            BorderBrush = UiTheme.S(UiTheme.Stroke),
            BorderThickness = new Thickness(0, 1, 0, 0),
            Child = _statusText
        };
        Grid.SetRow(bar, 2);
        return bar;
    }

    private void OnChannelsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (Dispatcher.UIThread.CheckAccess()) RefreshChannelList();
        else Dispatcher.UIThread.Post(RefreshChannelList);
    }

    private void RefreshChannelList()
    {
        string? previous = _selectedChannelName;
        _channelList.Children.Clear();

        foreach (var channel in _vm.Channels)
        {
            _channelList.Children.Add(BuildChannelRow(channel));
        }

        if (previous is null)
        {
            SelectNewChannel(preserveStatus: true);
            return;
        }

        bool exists = _vm.Channels.Any(c => string.Equals(c.Name, previous, StringComparison.OrdinalIgnoreCase));
        if (exists)
        {
            _selectedChannelName = previous;
            ApplySelectionToEditor(previous, preserveStatus: true);
        }
        else
        {
            SelectNewChannel(preserveStatus: true);
            SetStatus($"Канал «{previous}» больше недоступен.", isError: true);
        }

        UpdateChannelRowStyles();
    }

    private Control BuildChannelRow(ChannelInfo channel)
    {
        bool isSelected = string.Equals(channel.Name, _selectedChannelName, StringComparison.OrdinalIgnoreCase);

        var name = new TextBlock
        {
            Text = "#" + channel.Name,
            FontFamily = UiTheme.Font,
            FontSize = 13,
            FontWeight = FontWeight.SemiBold,
            Foreground = UiTheme.S(UiTheme.Text),
            TextTrimming = TextTrimming.CharacterEllipsis
        };

        var description = new TextBlock
        {
            Text = string.IsNullOrWhiteSpace(channel.Description) ? "Без описания" : channel.Description,
            FontFamily = UiTheme.Font,
            FontSize = 10.5,
            Foreground = UiTheme.S(UiTheme.Muted),
            TextTrimming = TextTrimming.CharacterEllipsis,
            Margin = new Thickness(0, 2, 0, 0)
        };

        var textStack = new StackPanel();
        textStack.Children.Add(name);
        textStack.Children.Add(description);

        var button = new Button
        {
            Tag = channel.Name,
            Content = textStack,
            Padding = new Thickness(12, 10),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            Background = isSelected ? UiTheme.S(UiTheme.Selection) : UiTheme.S(UiTheme.SurfaceLight),
            BorderBrush = isSelected ? UiTheme.S(UiTheme.Violet) : UiTheme.S(UiTheme.Stroke),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Cursor = new Cursor(StandardCursorType.Hand)
        };
        button.Click += (_, _) => SelectChannel(channel.Name);
        return button;
    }

    private void SelectNewChannel() => SelectNewChannel(preserveStatus: false);

    private void SelectNewChannel(bool preserveStatus)
    {
        _selectedChannelName = null;
        ResetDeleteConfirmation();
        _nameBox.Text = "";
        _descriptionBox.Text = "";
        _currentChannelNote.IsVisible = false;
        UpdateEditorMode();
        UpdateChannelRowStyles();
        if (!preserveStatus)
            SetStatus("Режим создания нового канала.", isError: false);
    }

    private void SelectChannel(string channelName)
    {
        var channel = _vm.Channels.FirstOrDefault(c => string.Equals(c.Name, channelName, StringComparison.OrdinalIgnoreCase));
        if (channel is null)
        {
            SelectNewChannel();
            return;
        }

        _selectedChannelName = channel.Name;
        ResetDeleteConfirmation();
        ApplySelectionToEditor(channel.Name, preserveStatus: false);
        UpdateChannelRowStyles();
    }

    private void ApplySelectionToEditor(string channelName, bool preserveStatus)
    {
        var channel = _vm.Channels.FirstOrDefault(c => string.Equals(c.Name, channelName, StringComparison.OrdinalIgnoreCase));
        if (channel is null)
        {
            SelectNewChannel(preserveStatus);
            return;
        }

        _nameBox.Text = channel.Name;
        _descriptionBox.Text = channel.Description;

        bool isCurrent = string.Equals(channel.Name, _vm.CurrentChannel, StringComparison.OrdinalIgnoreCase);
        _currentChannelNote.Text = isCurrent ? $"Текущий канал: #{_vm.CurrentChannel}" : "";
        _currentChannelNote.IsVisible = isCurrent;

        UpdateEditorMode();
        if (!preserveStatus)
            SetStatus($"Выбран канал #{channel.Name}.", isError: false);
    }

    private void UpdateChannelRowStyles()
    {
        foreach (var child in _channelList.Children)
        {
            if (child is not Button button) continue;
            bool isSelected = button.Tag is string name &&
                              string.Equals(name, _selectedChannelName, StringComparison.OrdinalIgnoreCase);
            button.Background = isSelected ? UiTheme.S(UiTheme.Selection) : UiTheme.S(UiTheme.SurfaceLight);
            button.BorderBrush = isSelected ? UiTheme.S(UiTheme.Violet) : UiTheme.S(UiTheme.Stroke);
        }
    }

    private void UpdateEditorMode()
    {
        bool hasSelection = !string.IsNullOrWhiteSpace(_selectedChannelName);
        _createButton.IsVisible = !hasSelection;
        _saveButton.IsVisible = hasSelection;

        bool isGeneral = hasSelection && string.Equals(_selectedChannelName, "общий", StringComparison.OrdinalIgnoreCase);
        _deleteButton.IsEnabled = hasSelection && !isGeneral && _vm.IsAdmin;
        if (!hasSelection || isGeneral)
            ResetDeleteConfirmation();

        ApplyAdminState();
    }

    private void ApplyAdminState()
    {
        bool canEdit = _vm.IsAdmin;
        _nameBox.IsEnabled = canEdit;
        _descriptionBox.IsEnabled = canEdit;
        _newChannelButton.IsEnabled = canEdit;
        _createButton.IsEnabled = canEdit;
        _saveButton.IsEnabled = canEdit;
        _closeButton.IsEnabled = true;
        _adminNote.IsVisible = !canEdit;

        bool hasSelection = !string.IsNullOrWhiteSpace(_selectedChannelName);
        bool isGeneral = hasSelection && string.Equals(_selectedChannelName, "общий", StringComparison.OrdinalIgnoreCase);
        _deleteButton.IsEnabled = canEdit && hasSelection && !isGeneral;
        if (!canEdit)
            ResetDeleteConfirmation();
    }

    private async Task CreateChannelAsync()
    {
        if (!EnsureAdmin()) return;

        string name = NormalizeChannelName(_nameBox.Text);
        string description = NormalizeDescription(_descriptionBox.Text);
        if (!ValidateName(name)) return;

        try
        {
            await _vm.CreateChannelAsync(name, description);
            _selectedChannelName = name;
            SetStatus($"Команда на создание канала #{name} отправлена.", isError: false);
        }
        catch (Exception ex)
        {
            SetStatus($"Не удалось создать канал: {ex.Message}", isError: true);
        }
    }

    private async Task SaveChannelAsync()
    {
        if (!EnsureAdmin()) return;
        if (string.IsNullOrWhiteSpace(_selectedChannelName))
        {
            SetStatus("Сначала выберите канал для редактирования.", isError: true);
            return;
        }

        string oldName = _selectedChannelName;
        string newName = NormalizeChannelName(_nameBox.Text);
        string description = NormalizeDescription(_descriptionBox.Text);
        if (!ValidateName(newName)) return;

        bool nameChanged = !string.Equals(oldName, newName, StringComparison.OrdinalIgnoreCase);
        var existing = _vm.Channels.FirstOrDefault(c => string.Equals(c.Name, oldName, StringComparison.OrdinalIgnoreCase));
        bool descriptionChanged = existing is null || !string.Equals(existing.Description, description, StringComparison.Ordinal);

        if (!nameChanged && !descriptionChanged)
        {
            SetStatus("Изменений нет.", isError: false);
            return;
        }

        try
        {
            if (nameChanged)
            {
                await _vm.RenameChannelAsync(oldName, newName);
                _selectedChannelName = newName;
            }

            if (descriptionChanged || nameChanged)
                await _vm.UpdateChannelDescriptionAsync(nameChanged ? newName : oldName, description);

            SetStatus(nameChanged
                ? $"Команда на сохранение канала #{newName} отправлена."
                : $"Команда на обновление описания #{oldName} отправлена.", isError: false);
            ResetDeleteConfirmation();
            UpdateChannelRowStyles();
        }
        catch (Exception ex)
        {
            SetStatus($"Не удалось сохранить канал: {ex.Message}", isError: true);
        }
    }

    private async Task DeleteChannelAsync()
    {
        if (!EnsureAdmin()) return;
        if (string.IsNullOrWhiteSpace(_selectedChannelName))
        {
            SetStatus("Сначала выберите канал для удаления.", isError: true);
            return;
        }

        string name = _selectedChannelName;
        if (string.Equals(name, "общий", StringComparison.OrdinalIgnoreCase))
        {
            SetStatus("Канал «общий» нельзя удалить.", isError: true);
            return;
        }

        if (!_deleteArmed)
        {
            _deleteArmed = true;
            _deleteButton.Content = "Точно удалить?";
            SetStatus($"Нажмите ещё раз, чтобы удалить канал #{name}.", isError: true);
            return;
        }

        try
        {
            await _vm.DeleteChannelAsync(name);
            SetStatus($"Команда на удаление канала #{name} отправлена.", isError: false);
            ResetDeleteConfirmation();
        }
        catch (Exception ex)
        {
            SetStatus($"Не удалось удалить канал: {ex.Message}", isError: true);
            ResetDeleteConfirmation();
        }
    }

    private bool EnsureAdmin()
    {
        if (_vm.IsAdmin) return true;
        ApplyAdminState();
        SetStatus("Управление каналами доступно администраторам.", isError: true);
        return false;
    }

    private bool ValidateName(string name)
    {
        if (!string.IsNullOrWhiteSpace(name)) return true;
        SetStatus("Введите имя канала.", isError: true);
        _nameBox.Focus();
        return false;
    }

    private static string NormalizeChannelName(string? value)
    {
        string name = (value ?? "").Trim().TrimStart('#');
        if (name.Length == 0) return "";
        // Пробелы заменяются на дефисы, чтобы имя канала было читаемым и валидным.
        return string.Join('-', name.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).Trim('-');
    }

    private static string NormalizeDescription(string? value)
    {
        string description = (value ?? "").Trim();
        return description.Length <= 120 ? description : description.Substring(0, 120);
    }

    private void ResetDeleteConfirmation()
    {
        _deleteArmed = false;
        _deleteButton.Content = "Удалить";
    }

    private void SetStatus(string message, bool isError)
    {
        _statusText.Text = message;
        _statusText.Foreground = UiTheme.S(isError ? UiTheme.Error : UiTheme.Cyan);
        _statusTimer.Stop();
        if (!string.IsNullOrWhiteSpace(message))
            _statusTimer.Start();
    }

    private static TextBlock SectionLabel(string text) => new()
    {
        Text = text,
        FontFamily = UiTheme.Font,
        FontSize = 9.5,
        FontWeight = FontWeight.SemiBold,
        Foreground = UiTheme.S(UiTheme.Muted),
        Margin = new Thickness(2, 0, 0, 8)
    };

    private static Button MakePrimaryButton(string text) => new()
    {
        Content = text,
        Height = 40,
        Padding = new Thickness(14, 0),
        FontFamily = UiTheme.Font,
        FontSize = 12.5,
        FontWeight = FontWeight.SemiBold,
        Foreground = UiTheme.S(UiTheme.Text),
        Background = UiTheme.Accent(),
        BorderThickness = new Thickness(0),
        CornerRadius = new CornerRadius(10),
        HorizontalContentAlignment = HorizontalAlignment.Center,
        VerticalContentAlignment = VerticalAlignment.Center,
        Cursor = new Cursor(StandardCursorType.Hand)
    };

    private static Button MakeSecondaryButton(string text) => new()
    {
        Content = text,
        Height = 40,
        Padding = new Thickness(14, 0),
        FontFamily = UiTheme.Font,
        FontSize = 12.5,
        FontWeight = FontWeight.SemiBold,
        Foreground = UiTheme.S(UiTheme.Text),
        Background = UiTheme.S(UiTheme.SurfaceLight),
        BorderBrush = UiTheme.S(UiTheme.Stroke),
        BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(10),
        HorizontalContentAlignment = HorizontalAlignment.Center,
        VerticalContentAlignment = VerticalAlignment.Center,
        Cursor = new Cursor(StandardCursorType.Hand)
    };

    private static Button MakeDangerButton(string text) => new()
    {
        Content = text,
        Height = 40,
        Padding = new Thickness(14, 0),
        FontFamily = UiTheme.Font,
        FontSize = 12.5,
        FontWeight = FontWeight.SemiBold,
        Foreground = UiTheme.S(UiTheme.Text),
        Background = UiTheme.S(UiTheme.Error, 150),
        BorderBrush = UiTheme.S(UiTheme.Error, 210),
        BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(10),
        HorizontalContentAlignment = HorizontalAlignment.Center,
        VerticalContentAlignment = VerticalAlignment.Center,
        Cursor = new Cursor(StandardCursorType.Hand)
    };
}