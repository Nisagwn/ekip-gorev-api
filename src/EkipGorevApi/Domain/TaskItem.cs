namespace EkipGorevApi.Domain;

/// <summary>Sıralama önemlidir: durum yalnızca bir sonraki değere geçebilir.</summary>
public enum TaskItemStatus
{
    ToDo,
    InProgress,
    Done
}

public enum TaskPriority
{
    Low,
    Medium,
    High
}

/// <summary>
/// Görev ve iş kuralları. Durum, atanan kişi ve alt görevler yalnızca buradaki metotlarla değişir;
/// böylece kurallar atlanarak kayıt yapılamaz.
/// </summary>
public class TaskItem(string title, int assigneeId, TaskPriority priority, DateOnly dueDate, DateTime createdAt)
{
    public const int MaxActiveTasksPerUser = 3;

    private readonly List<SubTask> _subTasks = [];
    private readonly List<StatusChange> _statusChanges = [];

    public int Id { get; private set; }
    public string Title { get; private set; } = title;
    public int AssigneeId { get; private set; } = assigneeId;
    public User? Assignee { get; private set; }
    public TaskPriority Priority { get; private set; } = priority;
    public DateOnly DueDate { get; private set; } = dueDate;
    public TaskItemStatus Status { get; private set; } = TaskItemStatus.ToDo;
    public DateTime CreatedAt { get; private set; } = createdAt;

    // Geçmişte de bulunan bu iki tarih, iş yükü raporu geçmiş tablosunu taramasın diye burada da tutulur.
    public DateTime? StartedAt { get; private set; }
    public DateTime? CompletedAt { get; private set; }

    public IReadOnlyCollection<SubTask> SubTasks => _subTasks;
    public IReadOnlyCollection<StatusChange> StatusChanges => _statusChanges;

    public void UpdateDetails(string title, TaskPriority priority, DateOnly dueDate)
    {
        Title = title;
        Priority = priority;
        DueDate = dueDate;
    }

    /// <param name="otherActiveTaskCount">Yeni atanan kişinin bu görev dışındaki In Progress görev sayısı.</param>
    public void AssignTo(int userId, int otherActiveTaskCount)
    {
        if (userId == AssigneeId)
            return;

        if (Status == TaskItemStatus.InProgress)
            EnsureActiveTaskLimit(otherActiveTaskCount);

        AssigneeId = userId;
    }

    /// <param name="otherActiveTaskCount">Atanan kişinin bu görev dışındaki In Progress görev sayısı.</param>
    public void ChangeStatus(TaskItemStatus newStatus, User changedBy, int otherActiveTaskCount, DateTime now)
    {
        if (changedBy.Id != AssigneeId && changedBy.Role != UserRole.Manager)
            throw new AppException(ErrorType.Forbidden, "status_change_forbidden",
                "Görevin durumunu yalnızca atanan kişi veya bir yönetici değiştirebilir.");

        if (newStatus != Status + 1)
            throw new AppException(ErrorType.RuleViolation, "invalid_status_transition",
                $"Durum {Status} iken {newStatus} yapılamaz. Durum yalnızca ToDo → InProgress → Done sırasıyla ilerler.");

        if (newStatus == TaskItemStatus.InProgress)
        {
            EnsureActiveTaskLimit(otherActiveTaskCount);
            StartedAt = now;
        }
        else
        {
            EnsureSubTasksCompleted();
            CompletedAt = now;
        }

        _statusChanges.Add(new StatusChange(Status, newStatus, changedBy.Id, now));
        Status = newStatus;
    }

    public SubTask AddSubTask(string title)
    {
        if (Status == TaskItemStatus.Done)
            throw new AppException(ErrorType.RuleViolation, "task_already_done",
                "Tamamlanmış göreve alt görev eklenemez.");

        var subTask = new SubTask(title);
        _subTasks.Add(subTask);
        return subTask;
    }

    private static void EnsureActiveTaskLimit(int otherActiveTaskCount)
    {
        if (otherActiveTaskCount >= MaxActiveTasksPerUser)
            throw new AppException(ErrorType.RuleViolation, "active_task_limit_reached",
                $"Görevin atandığı kişinin zaten {otherActiveTaskCount} InProgress görevi var. Sınır {MaxActiveTasksPerUser}.");
    }

    private void EnsureSubTasksCompleted()
    {
        var openCount = _subTasks.Count(s => !s.IsCompleted);
        if (openCount > 0)
            throw new AppException(ErrorType.RuleViolation, "open_subtasks",
                $"Görevin tamamlanmamış {openCount} alt görevi var.");
    }
}
