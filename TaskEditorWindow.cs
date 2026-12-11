using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;

namespace _18._11._26_client_CrossPlatform;

/// <summary>Диалог создания и редактирования задачи. Возвращает сохранённую карточку.</summary>
public sealed class TaskEditorWindow : Window
{
    private readonly TaskBoard _board;
    private readonly TaskCard? _task;
    private readonly string _actor;
    private readonly TextBox _title;
    private readonly TextBox _description;
    private readonly ComboBox _priority;
    private readonly ComboBox _status;
    private readonly ComboBox _assignee;
    private readonly DatePicker _deadline;
    private readonly TextBlock _error;

    public TaskEditorWindow(
        TaskBoard board,
        TaskCard? task,
        string defaultTitle,
        string defaultDescription,
        IReadOnlyList<string> assignees,
        string actor)
    {
        _board = board;
        _task = task;
        _actor = actor;

        Title = task is null ? "Новая задача" : $"Задача {task.Id}";
        Width = 540;
        Height = 690;
        MinWidth = 460;
        MinHeight = 580;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = UiTheme.S(UiTheme.Surface);
        RequestedThemeVariant = UiTheme.Variant;
        FontFamily = UiTheme.Font;

        _title = Field(task?.Title ?? defaultTitle);
        _description = Field(task?.Description ?? defaultDescription, 108);
        _description.AcceptsReturn = true;
        _description.TextWrapping = TextWrapping.Wrap;
        _description.VerticalContentAlignment = VerticalAlignment.Top;

        _priority = Picker(new[] { "Низкий", "Средний", "Высокий", "Критический" });
        _priority.SelectedIndex = (int)(task?.Priority ?? TaskPriority.Medium);

        _status = Picker(new[] { "Бэклог", "В работе", "На проверке", "Готово" });
        _status.SelectedIndex = (int)(task?.Status ?? TaskStatus.Backlog);

        var people = new List<string> { "Не назначен" };
        people.AddRange(assignees.Where(name => !string.IsNullOrWhiteSpace(name)).Distinct(StringComparer.OrdinalIgnoreCase));
        _assignee = Picker(people);
        int assigneeIndex = string.IsNullOrWhiteSpace(task?.Assignee)
            ? 0
            : Math.Max(0, people.FindIndex(name => name.Equals(task.Assignee, StringComparison.OrdinalIgnoreCase)));
        _assignee.SelectedIndex = assigneeIndex;

        _deadline = new DatePicker
        {
            SelectedDate = task?.Deadline is { } date
                ? new DateTimeOffset(date.Date)
                : new DateTimeOffset(DateTime.Today.AddDays(3)),
            Height = 42,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Background = UiTheme.S(UiTheme.Rail),
            BorderBrush = UiTheme.S(UiTheme.Stroke),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8)
        };

        _error = new TextBlock
        {
            FontSize = 11.5,
            Foreground = UiTheme.S(UiTheme.Error),
            TextWrapping = TextWrapping.Wrap,
            MinHeight = 18,
            Margin = new Thickness(0, 10, 0, 0)
        };

        Content = BuildContent(task);
        Opened += (_, _) => _title.Focus();
    }

    private Control BuildContent(TaskCard? task)
    {
        var root = new Grid { RowDefinitions = new RowDefinitions("*,Auto") };

        var stack = new StackPanel { Margin = new Thickness(26, 22, 26, 18) };
        stack.Children.Add(new TextBlock
        {
            Text = task is null ? "Новая задача" : $"Редактирование · {task.Id}",
            FontSize = 21,
            FontWeight = FontWeight.Bold,
            Foreground = UiTheme.S(UiTheme.Text)
        });
        stack.Children.Add(new TextBlock
        {
            Text = "Задача появится на скрам-доске и в истории спринта.",
            FontSize = 11.5,
            Foreground = UiTheme.S(UiTheme.Muted),
            Margin = new Thickness(0, 5, 0, 18)
        });

        stack.Children.Add(Label("НАЗВАНИЕ"));
        stack.Children.Add(_title);
        stack.Children.Add(Label("ОПИСАНИЕ", 14));
        stack.Children.Add(_description);

        var two = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,*"),
            Margin = new Thickness(0, 14, 0, 0)
        };
        var priorityBlock = new StackPanel();
        priorityBlock.Children.Add(Label("ПРИОРИТЕТ"));
        priorityBlock.Children.Add(_priority);
        two.Children.Add(priorityBlock);

        var statusBlock = new StackPanel { Margin = new Thickness(12, 0, 0, 0) };
        statusBlock.Children.Add(Label("КОЛОНКА"));
        statusBlock.Children.Add(_status);
        Grid.SetColumn(statusBlock, 1);
        two.Children.Add(statusBlock);
        stack.Children.Add(two);

        var twoMore = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,*"),
            Margin = new Thickness(0, 14, 0, 0)
        };
        var assigneeBlock = new StackPanel();
        assigneeBlock.Children.Add(Label("ИСПОЛНИТЕЛЬ"));
        assigneeBlock.Children.Add(_assignee);
        twoMore.Children.Add(assigneeBlock);

        var deadlineBlock = new StackPanel { Margin = new Thickness(12, 0, 0, 0) };
        deadlineBlock.Children.Add(Label("ДЕДЛАЙН"));
        deadlineBlock.Children.Add(_deadline);
        Grid.SetColumn(deadlineBlock, 1);
        twoMore.Children.Add(deadlineBlock);
        stack.Children.Add(twoMore);

        stack.Children.Add(_error);

        var scroll = new ScrollViewer
        {
            Content = stack,
            VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled
        };
        root.Children.Add(scroll);

        var footer = new Border
        {
            Background = UiTheme.S(UiTheme.Panel),
            BorderBrush = UiTheme.S(UiTheme.Stroke),
            BorderThickness = new Thickness(0, 1, 0, 0),
            Padding = new Thickness(26, 14)
        };
        var buttons = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto") };
        var hint = new TextBlock
        {
            Text = "Enter — сохранить",
            FontSize = 10.5,
            Foreground = UiTheme.S(UiTheme.Faint),
            VerticalAlignment = VerticalAlignment.Center
        };
        buttons.Children.Add(hint);

        var cancel = SecondaryButton("Отмена");
        cancel.Click += (_, _) => Close(null);
        Grid.SetColumn(cancel, 1);
        buttons.Children.Add(cancel);

        var save = PrimaryButton("Сохранить");
        save.Click += (_, _) => Save();
        save.Margin = new Thickness(10, 0, 0, 0);
        Grid.SetColumn(save, 2);
        buttons.Children.Add(save);

        footer.Child = buttons;
        Grid.SetRow(footer, 1);
        root.Children.Add(footer);

        _title.KeyDown += (_, e) =>
        {
            if (e.Key == Avalonia.Input.Key.Enter)
            {
                e.Handled = true;
                Save();
            }
        };

        return root;
    }

    private void Save()
    {
        string title = (_title.Text ?? "").Trim();
        if (title.Length == 0)
        {
            _error.Text = "Введите название задачи.";
            _title.Focus();
            return;
        }

        string description = (_description.Text ?? "").Trim();
        var priority = (TaskPriority)Math.Clamp(_priority.SelectedIndex, 0, 3);
        var status = (TaskStatus)Math.Clamp(_status.SelectedIndex, 0, 3);
        string assignee = _assignee.SelectedIndex <= 0 ? "" : _assignee.SelectedItem?.ToString() ?? "";
        DateTime? deadline = _deadline.SelectedDate?.Date;

        if (_task is null)
        {
            Close(_board.CreateTask(title, description, priority, status, assignee, deadline, _actor));
            return;
        }

        bool changed =
            _task.Title != title ||
            _task.Description != description ||
            _task.Priority != priority ||
            _task.Status != status ||
            !string.Equals(_task.Assignee, assignee, StringComparison.Ordinal) ||
            _task.Deadline?.Date != deadline;

        _task.Title = title;
        _task.Description = description;
        _task.Priority = priority;
        _task.Deadline = deadline;

        if (!string.Equals(_task.Assignee, assignee, StringComparison.Ordinal))
        {
            string previous = string.IsNullOrWhiteSpace(_task.Assignee) ? "не назначена" : _task.Assignee;
            string next = string.IsNullOrWhiteSpace(assignee) ? "не назначена" : assignee;
            _task.Assignee = assignee;
            _task.History.Add(new TaskHistoryEntry
            {
                Actor = _actor,
                Action = $"сменил(а) исполнителя: {previous} → {next}",
                CreatedAt = DateTime.Now
            });
        }

        if (_task.Status != status)
        {
            var previous = _task.Status;
            _task.Status = status;
            _task.History.Add(new TaskHistoryEntry
            {
                Actor = _actor,
                Action = $"переместил(а) задачу из «{TaskBoard.Label(previous)}» в «{TaskBoard.Label(status)}»",
                CreatedAt = DateTime.Now
            });
        }
        else if (changed)
        {
            _task.History.Add(new TaskHistoryEntry
            {
                Actor = _actor,
                Action = "обновил(а) детали задачи",
                CreatedAt = DateTime.Now
            });
        }

        _board.NotifyChanged();
        Close(_task);
    }

    private static TextBlock Label(string text, double top = 0) => new()
    {
        Text = text,
        FontSize = 9.5,
        FontWeight = FontWeight.SemiBold,
        Foreground = UiTheme.S(UiTheme.Muted),
        Margin = new Thickness(0, top, 0, 7)
    };

    private static TextBox Field(string text, double height = 44) => new()
    {
        Text = text,
        Height = height,
        FontFamily = UiTheme.Font,
        FontSize = 13.5,
        Background = UiTheme.S(UiTheme.Rail),
        BorderBrush = UiTheme.S(UiTheme.Stroke),
        BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(8),
        Padding = new Thickness(12, 10),
        Foreground = UiTheme.S(UiTheme.Text),
        CaretBrush = UiTheme.S(UiTheme.Violet),
        SelectionBrush = UiTheme.S(UiTheme.Violet, 110)
    };

    private static ComboBox Picker(IEnumerable<string> items) => new()
    {
        ItemsSource = items,
        Height = 42,
        HorizontalAlignment = HorizontalAlignment.Stretch,
        FontFamily = UiTheme.Font,
        FontSize = 12.5,
        Background = UiTheme.S(UiTheme.Rail),
        BorderBrush = UiTheme.S(UiTheme.Stroke),
        BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(8),
        Padding = new Thickness(10, 0),
        Foreground = UiTheme.S(UiTheme.Text)
    };

    private static Button PrimaryButton(string text) => new()
    {
        Content = text,
        Height = 40,
        Padding = new Thickness(22, 0),
        FontFamily = UiTheme.Font,
        FontSize = 12.5,
        FontWeight = FontWeight.SemiBold,
        Foreground = UiTheme.S(Colors.White),
        Background = UiTheme.S(UiTheme.Violet),
        BorderThickness = new Thickness(0),
        CornerRadius = new CornerRadius(8),
        HorizontalContentAlignment = HorizontalAlignment.Center,
        VerticalContentAlignment = VerticalAlignment.Center,
        Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand)
    };

    private static Button SecondaryButton(string text) => new()
    {
        Content = text,
        Height = 40,
        Padding = new Thickness(18, 0),
        FontFamily = UiTheme.Font,
        FontSize = 12.5,
        Foreground = UiTheme.S(UiTheme.Text),
        Background = UiTheme.S(UiTheme.Panel),
        BorderBrush = UiTheme.S(UiTheme.Stroke),
        BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(8),
        HorizontalContentAlignment = HorizontalAlignment.Center,
        VerticalContentAlignment = VerticalAlignment.Center,
        Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand)
    };
}
