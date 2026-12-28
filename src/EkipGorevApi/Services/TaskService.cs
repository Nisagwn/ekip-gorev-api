using EkipGorevApi.Contracts;
using EkipGorevApi.Data;
using EkipGorevApi.Domain;
using Microsoft.EntityFrameworkCore;

namespace EkipGorevApi.Services;

/// <summary>
/// Kuralların ihtiyaç duyduğu veriyi yükler, kararı <see cref="TaskItem"/>'a bırakır ve sonucu kaydeder.
/// </summary>
/// <remarks>
/// "Oku, kontrol et, yaz" yapan metotlar okumadan önce transaction açar. SQLite sağlayıcısı bunu
/// BEGIN IMMEDIATE ile başlatır; ikinci yazma isteği ilki bitene kadar bekler ve güncel veriyi okur.
/// </remarks>
public class TaskService(AppDbContext db, TimeProvider clock)
{
    public async Task<PagedResponse<TaskSummaryResponse>> ListAsync(TaskListQuery query)
    {
        var tasks = db.Tasks.AsQueryable();
        if (query.Status is { } status)
            tasks = tasks.Where(t => t.Status == status);
        if (query.AssigneeId is { } assigneeId)
            tasks = tasks.Where(t => t.AssigneeId == assigneeId);

        var totalCount = await tasks.CountAsync();
        var items = await tasks
            .OrderByDescending(t => t.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(t => new TaskSummaryResponse(
                t.Id, t.Title, t.AssigneeId, t.Assignee!.Name, t.Priority, t.DueDate, t.Status))
            .ToListAsync();

        return new PagedResponse<TaskSummaryResponse>(items, query.Page, query.PageSize, totalCount);
    }

    public async Task<TaskResponse> GetAsync(int id) => TaskResponse.From(await LoadTaskAsync(id));

    public async Task<TaskResponse> CreateAsync(SaveTaskRequest request)
    {
        var assignee = await LoadAssigneeAsync(request.AssigneeId!.Value);
        var task = new TaskItem(
            request.Title.Trim(), assignee.Id, request.Priority!.Value, request.DueDate!.Value, UtcNow);

        db.Tasks.Add(task);
        await db.SaveChangesAsync();
        return TaskResponse.From(task);
    }

    public async Task<TaskResponse> UpdateAsync(int id, SaveTaskRequest request)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();

        var task = await LoadTaskAsync(id);
        var assignee = await LoadAssigneeAsync(request.AssigneeId!.Value);
        task.AssignTo(assignee.Id, await CountOtherActiveTasksAsync(assignee.Id, task.Id));
        task.UpdateDetails(request.Title.Trim(), request.Priority!.Value, request.DueDate!.Value);

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return TaskResponse.From(task);
    }

    public async Task DeleteAsync(int id)
    {
        var deletedCount = await db.Tasks.Where(t => t.Id == id).ExecuteDeleteAsync();
        if (deletedCount == 0)
            throw TaskNotFound(id);
    }

    public async Task<TaskResponse> ChangeStatusAsync(int id, TaskItemStatus newStatus, User changedBy)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();

        var task = await LoadTaskAsync(id);
        var otherActiveTaskCount = await CountOtherActiveTasksAsync(task.AssigneeId, task.Id);
        task.ChangeStatus(newStatus, changedBy, otherActiveTaskCount, UtcNow);

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return TaskResponse.From(task);
    }

    public async Task<List<StatusChangeResponse>> GetHistoryAsync(int id)
    {
        if (!await db.Tasks.AnyAsync(t => t.Id == id))
            throw TaskNotFound(id);

        return await db.StatusChanges
            .Where(c => c.TaskItemId == id)
            .OrderBy(c => c.Id)
            .Select(c => new StatusChangeResponse(
                c.FromStatus, c.ToStatus, c.ChangedByUserId, c.ChangedByUser!.Name, c.ChangedAt))
            .ToListAsync();
    }

    public async Task<SubTaskResponse> AddSubTaskAsync(int taskId, string title)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();

        var task = await LoadTaskAsync(taskId);
        var subTask = task.AddSubTask(title.Trim());

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return SubTaskResponse.From(subTask);
    }

    public async Task<SubTaskResponse> CompleteSubTaskAsync(int taskId, int subTaskId)
    {
        var task = await LoadTaskAsync(taskId);
        var subTask = task.SubTasks.SingleOrDefault(s => s.Id == subTaskId)
            ?? throw new AppException(ErrorType.NotFound, "subtask_not_found",
                $"{taskId} numaralı görevin {subTaskId} numaralı alt görevi bulunamadı.");

        subTask.Complete();
        await db.SaveChangesAsync();
        return SubTaskResponse.From(subTask);
    }

    private DateTime UtcNow => clock.GetUtcNow().UtcDateTime;

    private async Task<TaskItem> LoadTaskAsync(int id) =>
        await db.Tasks.Include(t => t.Assignee).Include(t => t.SubTasks).SingleOrDefaultAsync(t => t.Id == id)
        ?? throw TaskNotFound(id);

    private async Task<User> LoadAssigneeAsync(int userId) =>
        await db.Users.FindAsync(userId)
        ?? throw new AppException(ErrorType.InvalidInput, "assignee_not_found",
            $"Atanan kişi bulunamadı: {userId}.");

    private Task<int> CountOtherActiveTasksAsync(int userId, int excludedTaskId) =>
        db.Tasks.CountAsync(t =>
            t.AssigneeId == userId && t.Status == TaskItemStatus.InProgress && t.Id != excludedTaskId);

    private static AppException TaskNotFound(int id) =>
        new(ErrorType.NotFound, "task_not_found", $"{id} numaralı görev bulunamadı.");
}
