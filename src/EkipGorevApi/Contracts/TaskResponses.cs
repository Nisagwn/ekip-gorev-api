using EkipGorevApi.Domain;

namespace EkipGorevApi.Contracts;

public record TaskSummaryResponse(
    int Id,
    string Title,
    int AssigneeId,
    string AssigneeName,
    TaskPriority Priority,
    DateOnly DueDate,
    TaskItemStatus Status);

public record TaskResponse(
    int Id,
    string Title,
    int AssigneeId,
    string AssigneeName,
    TaskPriority Priority,
    DateOnly DueDate,
    TaskItemStatus Status,
    DateTime CreatedAt,
    DateTime? StartedAt,
    DateTime? CompletedAt,
    IReadOnlyList<SubTaskResponse> SubTasks)
{
    public static TaskResponse From(TaskItem task) => new(
        task.Id,
        task.Title,
        task.AssigneeId,
        task.Assignee!.Name,
        task.Priority,
        task.DueDate,
        task.Status,
        task.CreatedAt,
        task.StartedAt,
        task.CompletedAt,
        task.SubTasks.OrderBy(s => s.Id).Select(SubTaskResponse.From).ToList());
}

public record SubTaskResponse(int Id, string Title, bool IsCompleted)
{
    public static SubTaskResponse From(SubTask subTask) => new(subTask.Id, subTask.Title, subTask.IsCompleted);
}

public record StatusChangeResponse(
    TaskItemStatus FromStatus,
    TaskItemStatus ToStatus,
    int ChangedByUserId,
    string ChangedByUserName,
    DateTime ChangedAt);

public record PagedResponse<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);
