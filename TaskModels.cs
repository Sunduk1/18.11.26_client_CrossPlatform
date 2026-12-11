using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using Avalonia.Media;

namespace _18._11._26_client_CrossPlatform;

public enum TaskStatus
{
    Backlog,
    InProgress,
    Review,
    Done
}

public enum TaskPriority
{
    Low,
    Medium,
    High,
    Critical
}

public sealed class ChecklistItem : INotifyPropertyChanged
{
    private bool _isDone;

    public string Title { get; set; } = "";

    public bool IsDone
    {
        get => _isDone;
        set
        {
            if (_isDone == value) return;
            _isDone = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsDone)));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}

public sealed class TaskComment
{
    public string Author { get; set; } = "";
    public string Text { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    [JsonIgnore] public string TimeLabel => CreatedAt.ToString("dd.MM · HH:mm");
}

public sealed class TaskHistoryEntry
{
    public string Actor { get; set; } = "";
    public string Action { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    [JsonIgnore] public string TimeLabel => CreatedAt.ToString("dd.MM · HH:mm");
}

public sealed class TaskCard : INotifyPropertyChanged
{
    private string _title = "";
    private string _description = "";
    private TaskStatus _status;
    private TaskPriority _priority;
    private string _assignee = "";
    private DateTime? _deadline;

    public string Id { get; set; } = "";
    public string Title { get => _title; set { _title = value; OnPropertyChanged(); } }
    public string Description { get => _description; set { _description = value; OnPropertyChanged(); } }
    public TaskStatus Status { get => _status; set { _status = value; OnPropertyChanged(); OnPropertyChanged(nameof(StatusLabel)); } }
    public TaskPriority Priority { get => _priority; set { _priority = value; OnPropertyChanged(); OnPropertyChanged(nameof(PriorityLabel)); } }
    public string Assignee { get => _assignee; set { _assignee = value; OnPropertyChanged(); OnPropertyChanged(nameof(HasAssignee)); } }
    public DateTime? Deadline { get => _deadline; set { _deadline = value; OnPropertyChanged(); OnPropertyChanged(nameof(DeadlineLabel)); OnPropertyChanged(nameof(IsOverdue)); } }

    public List<ChecklistItem> Checklist { get; set; } = new();
    public List<TaskComment> Comments { get; set; } = new();
    public List<TaskHistoryEntry> History { get; set; } = new();

    [JsonIgnore] public bool HasAssignee => !string.IsNullOrWhiteSpace(Assignee);
    [JsonIgnore] public bool IsOverdue => Deadline is { } date && date.Date < DateTime.Today && Status != TaskStatus.Done;

    [JsonIgnore]
    public string StatusLabel => Status switch
    {
        TaskStatus.Backlog => "Бэклог",
        TaskStatus.InProgress => "В работе",
        TaskStatus.Review => "На проверке",
        TaskStatus.Done => "Готово",
        _ => "—"
    };

    [JsonIgnore]
    public string PriorityLabel => Priority switch
    {
        TaskPriority.Low => "Низкий",
        TaskPriority.Medium => "Средний",
        TaskPriority.High => "Высокий",
        TaskPriority.Critical => "Критический",
        _ => "—"
    };

    [JsonIgnore]
    public Color PriorityColor => Priority switch
    {
        TaskPriority.Low => UiTheme.Cyan,
        TaskPriority.Medium => UiTheme.Yellow,
        TaskPriority.High => UiTheme.Orange,
        _ => UiTheme.Error
    };

    [JsonIgnore]
    public string DeadlineLabel => Deadline is { } date
        ? date.ToString("d MMM").Replace(".", "")
        : "Без срока";

    [JsonIgnore]
    public string ChecklistLabel
    {
        get
        {
            if (Checklist.Count == 0) return "Чек-лист пуст";
            return $"{Checklist.Count(item => item.IsDone)} / {Checklist.Count}";
        }
    }

    [JsonIgnore]
    public double ChecklistProgress =>
        Checklist.Count == 0 ? 0 : (double)Checklist.Count(item => item.IsDone) / Checklist.Count;

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public sealed class SprintInfo
{
    public string Name { get; set; } = "";
    public string Goal { get; set; } = "";
    public DateTime Start { get; set; } = DateTime.Today;
    public DateTime End { get; set; } = DateTime.Today.AddDays(14);

    [JsonIgnore] public string DateLabel => $"{Start:d MMM} — {End:d MMM}".Replace(".", "");
}

/// <summary>
/// Состояние скрам-доски. Синхронизируется через LAN-сервер и кэшируется
/// локально, поэтому история изменений не теряется после перезапуска.
/// </summary>
public sealed class TaskBoard
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public List<TaskCard> Tasks { get; set; } = new();
    public SprintInfo? Sprint { get; set; }

    /// <summary>Короткое описание последнего действия для чата «уведомления».</summary>
    [JsonIgnore]
    public string? LastAction { get; set; }

    [JsonIgnore] public int DoneCount => Tasks.Count(t => t.Status == TaskStatus.Done);
    [JsonIgnore] public int TotalCount => Tasks.Count;

    [JsonIgnore]
    public double SprintProgress => TotalCount == 0 ? 0 : (double)DoneCount / TotalCount;

    public event EventHandler? Changed;

    public static TaskBoard Load()
    {
        // Доска приходит с сервера и из локального кэша; демо-данные не создаются.
        return new TaskBoard();
    }

    public string ToJson() => JsonSerializer.Serialize(this, JsonOptions);

    public void ApplyJson(string json)
    {
        try
        {
            var loaded = JsonSerializer.Deserialize<TaskBoard>(json, JsonOptions);
            if (loaded is null) return;
            Tasks = loaded.Tasks ?? new List<TaskCard>();
            Sprint = loaded.Sprint;
            LastAction = null;
        }
        catch
        {
            // Повреждённое состояние не должно ломать доску.
        }
    }

    public void NotifyChanged()
    {
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public string NextTaskId()
    {
        int max = 100;
        foreach (var task in Tasks)
        {
            string digits = string.Concat(task.Id.Where(char.IsDigit));
            if (int.TryParse(digits, out int number) && number > max) max = number;
        }

        return $"T-{max + 1}";
    }

    public TaskCard CreateTask(string title, string description, TaskPriority priority,
        TaskStatus status, string assignee, DateTime? deadline, string actor)
    {
        var task = new TaskCard
        {
            Id = NextTaskId(),
            Title = title.Trim(),
            Description = description.Trim(),
            Priority = priority,
            Status = status,
            Assignee = string.IsNullOrWhiteSpace(assignee) ? "" : assignee.Trim(),
            Deadline = deadline
        };

        task.History.Add(new TaskHistoryEntry
        {
            Actor = actor,
            Action = $"создал(а) задачу в колонке «{task.StatusLabel}»",
            CreatedAt = DateTime.Now
        });

        Tasks.Add(task);
        LastAction = $"{actor} создал(а) задачу {task.Id} «{task.Title}».";
        NotifyChanged();
        return task;
    }

    public void DeleteTask(TaskCard task, string actor)
    {
        if (!Tasks.Remove(task)) return;
        LastAction = $"{actor} удалил(а) задачу {task.Id} «{task.Title}».";
        NotifyChanged();
    }

    public void TakeTask(TaskCard task, string actor)
    {
        task.Assignee = actor;
        task.History.Add(new TaskHistoryEntry
        {
            Actor = actor,
            Action = "взял(а) задачу в работу",
            CreatedAt = DateTime.Now
        });

        if (task.Status == TaskStatus.Backlog)
        {
            task.Status = TaskStatus.InProgress;
            task.History.Add(new TaskHistoryEntry
            {
                Actor = actor,
                Action = "переместил(а) задачу в «В работе»",
                CreatedAt = DateTime.Now
            });
        }

        LastAction = $"{actor} взял(а) в работу задачу {task.Id}.";
        NotifyChanged();
    }

    public void MoveTask(TaskCard task, TaskStatus status, string actor)
    {
        if (task.Status == status) return;

        var previous = task.Status;
        task.Status = status;
        task.History.Add(new TaskHistoryEntry
        {
            Actor = actor,
            Action = $"переместил(а) задачу из «{Label(previous)}» в «{Label(status)}»",
            CreatedAt = DateTime.Now
        });

        LastAction = $"{actor} переместил(а) задачу {task.Id} в «{Label(status)}».";
        NotifyChanged();
    }

    public void AddComment(TaskCard task, string author, string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        task.Comments.Add(new TaskComment
        {
            Author = author,
            Text = text.Trim(),
            CreatedAt = DateTime.Now
        });
        LastAction = $"{author} оставил(а) комментарий к задаче {task.Id}.";
        NotifyChanged();
    }

    public void CreateSprint(string name, string goal, DateTime end)
    {
        Sprint = new SprintInfo
        {
            Name = name.Trim(),
            Goal = goal.Trim(),
            Start = DateTime.Today,
            End = end.Date
        };
        LastAction = $"Создан спринт «{Sprint.Name}».";
        NotifyChanged();
    }

    public void DeleteSprint(string actor)
    {
        if (Sprint is null) return;
        string name = Sprint.Name;
        Sprint = null;
        LastAction = $"{actor} удалил(а) спринт «{name}».";
        NotifyChanged();
    }

    public static string Label(TaskStatus status) => status switch
    {
        TaskStatus.Backlog => "Бэклог",
        TaskStatus.InProgress => "В работе",
        TaskStatus.Review => "На проверке",
        TaskStatus.Done => "Готово",
        _ => "—"
    };

}
