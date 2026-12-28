namespace EkipGorevApi.Domain;

public class StatusChange(TaskItemStatus fromStatus, TaskItemStatus toStatus, int changedByUserId, DateTime changedAt)
{
    public int Id { get; private set; }
    public int TaskItemId { get; private set; }
    public TaskItemStatus FromStatus { get; private set; } = fromStatus;
    public TaskItemStatus ToStatus { get; private set; } = toStatus;
    public int ChangedByUserId { get; private set; } = changedByUserId;
    public User? ChangedByUser { get; private set; }
    public DateTime ChangedAt { get; private set; } = changedAt;
}
