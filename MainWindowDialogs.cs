using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;

namespace _18._11._26_client_CrossPlatform;

/// <summary>
/// Модальные диалоги управления пространствами, участниками и чатами.
/// Вынесены из MainWindow.cs отдельным partial-файлом, чтобы не раздувать основной код.
/// </summary>
public sealed partial class MainWindow : Window
{
    // ------------------------------------------------------------------ Пространства

    private async Task ShowWorkspaceDialog(WorkspaceInfo? workspace)
    {
        bool editing = workspace is not null;

        var window = CreateDialogWindow(
            editing ? "Настройки пространства" : "Новое пространство",
            460);

        var name = DialogField(workspace?.Name ?? "");
        var description = DialogField(workspace?.Description ?? "");
        MakeMultiline(description, 84);

        var error = DialogError();
        name.TextChanged += (_, _) => error.IsVisible = false;

        var body = new StackPanel { Margin = new Thickness(24, 22, 24, 18) };
        body.Children.Add(DialogHeader(
            editing ? "Настройки пространства" : "Новое пространство",
            editing
                ? "Название и описание видны всем участникам пространства."
                : "Пространство объединяет каналы, участников и задачи команды."));
        body.Children.Add(DialogLabel("НАЗВАНИЕ"));
        body.Children.Add(name);
        body.Children.Add(DialogLabel("ОПИСАНИЕ", 14));
        body.Children.Add(description);
        body.Children.Add(error);

        var cancel = SecondaryButton("Отмена", 38);
        cancel.Click += (_, _) => window.Close();

        var submit = PrimaryButton(editing ? "Сохранить" : "Создать", 38);
        submit.Click += async (_, _) =>
        {
            string value = (name.Text ?? "").Trim();
            if (value.Length == 0)
            {
                error.Text = "Введите название пространства.";
                error.IsVisible = true;
                name.Focus();
                return;
            }

            string desc = (description.Text ?? "").Trim();
            submit.IsEnabled = false;
            cancel.IsEnabled = false;
            try
            {
                if (editing)
                    await _vm.UpdateWorkspaceAsync(workspace!.Id, value, desc);
                else
                    await _vm.CreateWorkspaceAsync(value, desc);

                if (window.IsVisible) window.Close();
                Toast(editing ? $"Пространство «{value}» обновлено" : $"Пространство «{value}» создано");
            }
            catch (Exception ex)
            {
                error.Text = "Не удалось сохранить: " + ex.Message;
                error.IsVisible = true;
                submit.IsEnabled = true;
                cancel.IsEnabled = true;
            }
        };

        window.Content = DialogRoot(body, DialogFooter(cancel, submit));
        window.Opened += (_, _) => name.Focus();

        await window.ShowDialog(this);
    }

    // ------------------------------------------------------------------ Участники

    private async Task ShowMembersDialog(WorkspaceInfo? workspace)
    {
        var target = workspace ?? _vm.CurrentWorkspace;
        if (target is null) return;

        var window = CreateDialogWindow("Участники пространства", 520);
        window.MaxHeight = 620;

        var error = DialogError();

        var username = DialogField("");
        username.Watermark = "Логин участника";
        username.Height = 40;
        username.TextChanged += (_, _) => error.IsVisible = false;

        var body = new StackPanel { Margin = new Thickness(24, 22, 24, 18) };
        body.Children.Add(DialogHeader(
            "Участники пространства",
            $"«{target.Name}» · {_vm.WorkspaceMembers.Count} в составе"));

        var addRow = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        addRow.Children.Add(username);

        var add = PrimaryButton("Добавить", 40);
        add.Margin = new Thickness(8, 0, 0, 0);
        add.MinWidth = 96;
        Grid.SetColumn(add, 1);
        addRow.Children.Add(add);

        body.Children.Add(DialogLabel("ЛОГИН УЧАСТНИКА"));
        body.Children.Add(addRow);
        body.Children.Add(error);

        var memberNames = _vm.WorkspaceMembers
            .Select(member => member.Username)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var candidates = _vm.OnlineUsers.Concat(_vm.OfflineUsers)
            .Where(user => !user.IsSelf && !memberNames.Contains(user.Username))
            .ToList();
        if (candidates.Count > 0)
        {
            body.Children.Add(new TextBlock
            {
                Text = "ИЗ СЕТИ",
                FontFamily = UiTheme.Font,
                FontSize = 9,
                FontWeight = FontWeight.SemiBold,
                Foreground = UiTheme.S(UiTheme.Faint),
                Margin = new Thickness(0, 12, 0, 2)
            });
            var chips = new WrapPanel();
            foreach (var user in candidates)
            {
                var chip = LinkButton($"{user.Name} · @{user.Username}", user.IsOffline ? UiTheme.Muted : UiTheme.Cyan);
                chip.Margin = new Thickness(0, 0, 12, 4);
                string login = user.Username;
                chip.Click += (_, _) =>
                {
                    username.Text = login;
                    username.Focus();
                    error.IsVisible = false;
                };
                ToolTip.SetTip(chip, "Подставить логин в поле добавления");
                chips.Children.Add(chip);
            }
            body.Children.Add(chips);
        }

        body.Children.Add(new Border
        {
            Height = 1,
            Background = UiTheme.S(UiTheme.Stroke),
            Margin = new Thickness(0, 16, 0, 10)
        });

        body.Children.Add(new TextBlock
        {
            Text = $"СОСТАВ — {_vm.WorkspaceMembers.Count}",
            FontFamily = UiTheme.Font,
            FontSize = 9,
            FontWeight = FontWeight.SemiBold,
            Foreground = UiTheme.S(UiTheme.Faint),
            Margin = new Thickness(0, 0, 0, 6)
        });

        if (_vm.WorkspaceMembers.Count == 0)
        {
            body.Children.Add(new Border
            {
                Background = UiTheme.S(UiTheme.Rail),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(14, 16),
                Child = new TextBlock
                {
                    Text = "В пространстве пока нет участников. Добавьте первого по логину.",
                    FontFamily = UiTheme.Font,
                    FontSize = 11,
                    Foreground = UiTheme.S(UiTheme.Muted),
                    TextWrapping = TextWrapping.Wrap
                }
            });
        }
        else
        {
            var members = _vm.WorkspaceMembers.ToList();
            foreach (var member in members)
                body.Children.Add(BuildMemberDialogRow(member, window, target.Id));
        }

        add.Click += async (_, _) =>
        {
            string value = (username.Text ?? "").Trim();
            if (value.Length == 0)
            {
                error.Text = "Введите логин участника.";
                error.IsVisible = true;
                username.Focus();
                return;
            }

            add.IsEnabled = false;
            username.IsEnabled = false;
            try
            {
                await _vm.AddMemberAsync(value, target.Id);
                if (window.IsVisible) window.Close();
                Toast($"Добавляем участника {value}…");
            }
            catch (Exception ex)
            {
                error.Text = "Не удалось добавить: " + ex.Message;
                error.IsVisible = true;
                add.IsEnabled = true;
                username.IsEnabled = true;
            }
        };

        var close = SecondaryButton("Закрыть", 38);
        close.Click += (_, _) => window.Close();

        window.Content = DialogRoot(body, DialogFooter(null, close), scrollMaxHeight: 520);
        window.Opened += (_, _) => username.Focus();

        await window.ShowDialog(this);
    }

    private Control BuildMemberDialogRow(MemberInfo member, Window window, string workspaceId)
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto,Auto") };

        grid.Children.Add(UiTheme.Avatar(member.Name, 30));

        var info = new StackPanel
        {
            Margin = new Thickness(10, 0, 8, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
        info.Children.Add(new TextBlock
        {
            Text = member.Name,
            FontFamily = UiTheme.Font,
            FontSize = 12,
            FontWeight = FontWeight.SemiBold,
            Foreground = UiTheme.S(member.IsOnline ? UiTheme.Text : UiTheme.Muted),
            TextTrimming = TextTrimming.CharacterEllipsis
        });
        info.Children.Add(new TextBlock
        {
            Text = $"{member.RoleLabel} · {member.PresenceLabel} · @{member.Username}",
            FontFamily = UiTheme.Font,
            FontSize = 9.5,
            Foreground = UiTheme.S(member.IsOwner ? UiTheme.Cyan : UiTheme.Faint),
            TextTrimming = TextTrimming.CharacterEllipsis
        });
        Grid.SetColumn(info, 1);
        grid.Children.Add(info);

        var glyph = PresenceDot(member.Presence, member.IsOnline, member.PresenceLabel, 11);
        glyph.Margin = new Thickness(0, 0, 6, 0);
        Grid.SetColumn(glyph, 2);
        grid.Children.Add(glyph);

        if (!member.IsOwner)
        {
            var remove = LinkButton("Удалить", UiTheme.Error);
            remove.VerticalAlignment = VerticalAlignment.Center;
            remove.Click += async (_, _) =>
            {
                remove.IsEnabled = false;
                try
                {
                    await _vm.RemoveMemberAsync(member.Username, workspaceId);
                    if (window.IsVisible) window.Close();
                    Toast($"Удаляем участника {member.Name}…");
                }
                catch
                {
                    remove.IsEnabled = true;
                }
            };
            Grid.SetColumn(remove, 3);
            grid.Children.Add(remove);
        }

        return new Border
        {
            Background = UiTheme.S(UiTheme.Rail),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(8, 5),
            Margin = new Thickness(0, 2),
            Child = grid
        };
    }

    // ------------------------------------------------------------------ Чаты

    private async Task ShowChatDialog(ChannelInfo? chat)
    {
        bool editing = chat is not null;

        var window = CreateDialogWindow(
            editing ? "Настройки чата" : "Новый чат",
            440);

        var name = DialogField(chat?.Name ?? "");
        var description = DialogField(chat?.Description ?? "");
        MakeMultiline(description, 80);

        var error = DialogError();
        name.TextChanged += (_, _) => error.IsVisible = false;

        var body = new StackPanel { Margin = new Thickness(24, 22, 24, 18) };
        body.Children.Add(DialogHeader(
            editing ? "Настройки чата" : "Новый чат",
            editing
                ? "Переименование сразу отразится в списке каналов."
                : "Текстовый канал внутри текущего пространства."));
        body.Children.Add(DialogLabel("НАЗВАНИЕ"));
        body.Children.Add(name);
        body.Children.Add(DialogLabel("ОПИСАНИЕ", 14));
        body.Children.Add(description);
        body.Children.Add(error);

        var cancel = SecondaryButton("Отмена", 38);
        cancel.Click += (_, _) => window.Close();

        var submit = PrimaryButton(editing ? "Сохранить" : "Создать", 38);
        submit.Click += async (_, _) =>
        {
            string value = (name.Text ?? "").Trim();
            if (value.Length == 0)
            {
                error.Text = "Введите название чата.";
                error.IsVisible = true;
                name.Focus();
                return;
            }

            string desc = (description.Text ?? "").Trim();
            submit.IsEnabled = false;
            cancel.IsEnabled = false;
            try
            {
                if (editing)
                {
                    bool renamed = !string.Equals(value, chat!.Name, StringComparison.Ordinal);
                    bool described = !string.Equals(desc, chat.Description, StringComparison.Ordinal);
                    if (renamed || described)
                        await _vm.UpdateChannelAsync(chat.Name, value, desc);
                }
                else
                {
                    await _vm.CreateChannelAsync(value, desc);
                }

                if (window.IsVisible) window.Close();
                Toast(editing ? $"Чат #{value} обновлён" : $"Чат #{value} создан");
            }
            catch (Exception ex)
            {
                error.Text = "Не удалось сохранить: " + ex.Message;
                error.IsVisible = true;
                submit.IsEnabled = true;
                cancel.IsEnabled = true;
            }
        };

        window.Content = DialogRoot(body, DialogFooter(cancel, submit));
        window.Opened += (_, _) => name.Focus();

        await window.ShowDialog(this);
    }

    // ------------------------------------------------------------------ Подтверждения удаления

    private async Task DeleteWorkspaceAsync(WorkspaceInfo workspace)
    {
        var window = CreateDialogWindow("Удаление пространства", 440);

        var body = new StackPanel { Margin = new Thickness(24, 22, 24, 18) };
        body.Children.Add(DialogHeader(
            "Удалить пространство?",
            "Удалить пространство «" + workspace.Name + "»? Это действие необратимо."));

        body.Children.Add(new Border
        {
            Background = UiTheme.S(30, 242, 63, 67),
            BorderBrush = UiTheme.S(90, 242, 63, 67),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(12, 10),
            Child = new TextBlock
            {
                Text = "Все каналы, сообщения и задачи этого пространства будут потеряны.",
                FontFamily = UiTheme.Font,
                FontSize = 11,
                Foreground = UiTheme.S(UiTheme.Muted),
                TextWrapping = TextWrapping.Wrap
            }
        });

        var cancel = SecondaryButton("Отмена", 38);
        cancel.Click += (_, _) => window.Close();

        var confirm = DangerButton("Удалить", 38);
        confirm.Click += async (_, _) =>
        {
            confirm.IsEnabled = false;
            cancel.IsEnabled = false;
            try
            {
                await _vm.DeleteWorkspaceAsync(workspace.Id);
                if (window.IsVisible) window.Close();
                Toast($"Пространство «{workspace.Name}» удалено");
            }
            catch
            {
                confirm.IsEnabled = true;
                cancel.IsEnabled = true;
            }
        };

        window.Content = DialogRoot(body, DialogFooter(cancel, confirm));
        await window.ShowDialog(this);
    }

    private async Task DeleteChatAsync(ChannelInfo chat)
    {
        var window = CreateDialogWindow("Удаление чата", 420);

        var body = new StackPanel { Margin = new Thickness(24, 22, 24, 18) };
        body.Children.Add(DialogHeader(
            "Удалить чат?",
            $"Удалить чат #{chat.Name}? Это действие необратимо."));

        body.Children.Add(new Border
        {
            Background = UiTheme.S(30, 242, 63, 67),
            BorderBrush = UiTheme.S(90, 242, 63, 67),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(12, 10),
            Child = new TextBlock
            {
                Text = "История сообщений канала будет удалена у всех участников.",
                FontFamily = UiTheme.Font,
                FontSize = 11,
                Foreground = UiTheme.S(UiTheme.Muted),
                TextWrapping = TextWrapping.Wrap
            }
        });

        var cancel = SecondaryButton("Отмена", 38);
        cancel.Click += (_, _) => window.Close();

        var confirm = DangerButton("Удалить", 38);
        confirm.Click += async (_, _) =>
        {
            confirm.IsEnabled = false;
            cancel.IsEnabled = false;
            try
            {
                await _vm.DeleteChannelAsync(chat.Name);
                if (window.IsVisible) window.Close();
                Toast($"Чат #{chat.Name} удалён");
            }
            catch
            {
                confirm.IsEnabled = true;
                cancel.IsEnabled = true;
            }
        };

        window.Content = DialogRoot(body, DialogFooter(cancel, confirm));
        await window.ShowDialog(this);
    }

    // ------------------------------------------------------------------ Помощники диалогов

    private static Window CreateDialogWindow(string title, double width)
    {
        var window = new Window
        {
            Title = title,
            Width = width,
            SizeToContent = SizeToContent.Height,
            CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Background = UiTheme.S(UiTheme.Panel),
            RequestedThemeVariant = UiTheme.Variant,
            FontFamily = UiTheme.Font
        };
        window.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape) window.Close();
        };
        return window;
    }

    private static Control DialogHeader(string title, string hint)
    {
        var stack = new StackPanel();
        stack.Children.Add(new TextBlock
        {
            Text = title,
            FontFamily = UiTheme.Font,
            FontSize = 18,
            FontWeight = FontWeight.Bold,
            Foreground = UiTheme.S(UiTheme.Text)
        });
        stack.Children.Add(new TextBlock
        {
            Text = hint,
            FontFamily = UiTheme.Font,
            FontSize = 11.5,
            LineHeight = 17,
            Foreground = UiTheme.S(UiTheme.Muted),
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 6, 0, 16)
        });
        return stack;
    }

    private static TextBlock DialogLabel(string text, double top = 0) => new()
    {
        Text = text,
        FontFamily = UiTheme.Font,
        FontSize = 9.5,
        FontWeight = FontWeight.SemiBold,
        Foreground = UiTheme.S(UiTheme.Muted),
        Margin = new Thickness(0, top, 0, 7)
    };

    private static TextBox DialogField(string text) => new()
    {
        Text = text,
        Height = 42,
        FontFamily = UiTheme.Font,
        FontSize = 13,
        Background = UiTheme.S(UiTheme.Rail),
        BorderBrush = UiTheme.S(UiTheme.Stroke),
        BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(8),
        Padding = new Thickness(12, 0),
        Foreground = UiTheme.S(UiTheme.Text),
        CaretBrush = UiTheme.S(UiTheme.Violet),
        SelectionBrush = UiTheme.S(90, 88, 101, 242),
        VerticalContentAlignment = VerticalAlignment.Center
    };

    private static void MakeMultiline(TextBox box, double height)
    {
        box.Height = height;
        box.AcceptsReturn = true;
        box.TextWrapping = TextWrapping.Wrap;
        box.VerticalContentAlignment = VerticalAlignment.Top;
        box.Padding = new Thickness(12, 9);
    }

    private static TextBlock DialogError() => new()
    {
        FontFamily = UiTheme.Font,
        FontSize = 11.5,
        Foreground = UiTheme.S(UiTheme.Error),
        IsVisible = false,
        TextWrapping = TextWrapping.Wrap,
        Margin = new Thickness(0, 8, 0, 0)
    };

    private static Control DialogRoot(Control content, Control footer, double? scrollMaxHeight = null)
    {
        var root = new Grid { RowDefinitions = new RowDefinitions("*,Auto") };

        Control body = content;
        if (scrollMaxHeight is not null)
        {
            body = new ScrollViewer
            {
                Content = content,
                MaxHeight = scrollMaxHeight.Value,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
            };
        }

        root.Children.Add(body);
        Grid.SetRow(footer, 1);
        root.Children.Add(footer);
        return root;
    }

    private static Border DialogFooter(Button? cancel, Button submit)
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto") };

        if (cancel is not null)
        {
            cancel.Margin = new Thickness(0, 0, 8, 0);
            Grid.SetColumn(cancel, 1);
            grid.Children.Add(cancel);
        }

        Grid.SetColumn(submit, 2);
        grid.Children.Add(submit);

        return new Border
        {
            Background = UiTheme.S(UiTheme.Rail),
            BorderBrush = UiTheme.S(UiTheme.Stroke),
            BorderThickness = new Thickness(0, 1, 0, 0),
            Padding = new Thickness(24, 14),
            Child = grid
        };
    }

    private static Button DangerButton(string text, double height = 38)
    {
        var button = new Button
        {
            Content = text,
            Height = height,
            MinWidth = 96,
            Padding = new Thickness(16, 0),
            FontFamily = UiTheme.Font,
            FontSize = 11.5,
            FontWeight = FontWeight.SemiBold,
            Foreground = UiTheme.S(Colors.White),
            Background = UiTheme.S(UiTheme.Error),
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(7),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            Cursor = new Cursor(StandardCursorType.Hand)
        };
        button.PointerEntered += (_, _) => button.Background = UiTheme.S(200, 45, 49);
        button.PointerExited += (_, _) => button.Background = UiTheme.S(UiTheme.Error);
        return button;
    }
}
