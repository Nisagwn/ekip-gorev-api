using EkipGorevApi.Domain;

namespace EkipGorevApi.Tests;

/// <summary>İş kurallarını veritabanı ve HTTP olmadan sınar.</summary>
public class TaskItemRuleTests
{
    private static readonly DateTime Now = new(2026, 1, 15, 12, 0, 0, DateTimeKind.Utc);
    private static readonly User Manager = new() { Id = 1, Name = "Ayşe", Role = UserRole.Manager };
    private static readonly User Assignee = new() { Id = 2, Name = "Mehmet", Role = UserRole.Member };
    private static readonly User OtherMember = new() { Id = 3, Name = "Zeynep", Role = UserRole.Member };

    // Kural 1: durum birer adım ilerler

    [Fact]
    public void Status_moves_forward_one_step_at_a_time()
    {
        var task = NewTask();

        task.ChangeStatus(TaskItemStatus.InProgress, Assignee, 0, Now);
        task.ChangeStatus(TaskItemStatus.Done, Assignee, 0, Now.AddHours(5));

        Assert.Equal(TaskItemStatus.Done, task.Status);
        Assert.Equal(Now, task.StartedAt);
        Assert.Equal(Now.AddHours(5), task.CompletedAt);
    }

    [Theory]
    [InlineData(TaskItemStatus.ToDo, TaskItemStatus.ToDo)]
    [InlineData(TaskItemStatus.ToDo, TaskItemStatus.Done)]
    [InlineData(TaskItemStatus.InProgress, TaskItemStatus.ToDo)]
    [InlineData(TaskItemStatus.InProgress, TaskItemStatus.InProgress)]
    [InlineData(TaskItemStatus.Done, TaskItemStatus.InProgress)]
    [InlineData(TaskItemStatus.Done, TaskItemStatus.ToDo)]
    public void Any_other_transition_is_rejected(TaskItemStatus from, TaskItemStatus to)
    {
        var task = NewTask(from);

        AssertRejected("invalid_status_transition", () => task.ChangeStatus(to, Manager, 0, Now));
        Assert.Equal(from, task.Status);
    }

    // Kural 2: açık alt görev varken tamamlanamaz

    [Fact]
    public void Task_with_an_open_subtask_cannot_be_completed()
    {
        var task = NewTask(TaskItemStatus.InProgress);
        task.AddSubTask("Bir").Complete();
        task.AddSubTask("İki").Complete();
        var last = task.AddSubTask("Üç");

        AssertRejected("open_subtasks", () => task.ChangeStatus(TaskItemStatus.Done, Assignee, 0, Now));

        last.Complete();
        task.ChangeStatus(TaskItemStatus.Done, Assignee, 0, Now);
        Assert.Equal(TaskItemStatus.Done, task.Status);
    }

    [Fact]
    public void Subtask_cannot_be_added_to_a_completed_task()
    {
        var task = NewTask(TaskItemStatus.Done);

        AssertRejected("task_already_done", () => task.AddSubTask("Geç kaldı"));
    }

    // Kural 3: en fazla 3 aktif görev

    [Fact]
    public void Third_active_task_can_be_started_but_fourth_cannot()
    {
        NewTask().ChangeStatus(TaskItemStatus.InProgress, Assignee, otherActiveTaskCount: 2, Now);

        AssertRejected("active_task_limit_reached",
            () => NewTask().ChangeStatus(TaskItemStatus.InProgress, Assignee, otherActiveTaskCount: 3, Now));
    }

    [Fact]
    public void Active_task_cannot_be_assigned_to_a_user_at_the_limit()
    {
        var task = NewTask(TaskItemStatus.InProgress);

        AssertRejected("active_task_limit_reached", () => task.AssignTo(OtherMember.Id, otherActiveTaskCount: 3));
        Assert.Equal(Assignee.Id, task.AssigneeId);
    }

    [Theory]
    [InlineData(TaskItemStatus.ToDo)]
    [InlineData(TaskItemStatus.Done)]
    public void Inactive_task_can_be_assigned_to_a_user_at_the_limit(TaskItemStatus status)
    {
        var task = NewTask(status);

        task.AssignTo(OtherMember.Id, otherActiveTaskCount: 3);

        Assert.Equal(OtherMember.Id, task.AssigneeId);
    }

    // Kural 4: yalnızca atanan kişi veya yönetici

    [Fact]
    public void Other_members_cannot_change_status_but_manager_can()
    {
        var task = NewTask();

        AssertRejected("status_change_forbidden",
            () => task.ChangeStatus(TaskItemStatus.InProgress, OtherMember, 0, Now));

        task.ChangeStatus(TaskItemStatus.InProgress, Manager, 0, Now);
        Assert.Equal(TaskItemStatus.InProgress, task.Status);
    }

    // Kural 5: her değişiklik kaydedilir

    [Fact]
    public void Only_successful_status_changes_are_recorded()
    {
        var task = NewTask();

        task.ChangeStatus(TaskItemStatus.InProgress, Manager, 0, Now);
        AssertRejected("status_change_forbidden", () => task.ChangeStatus(TaskItemStatus.Done, OtherMember, 0, Now));

        var change = Assert.Single(task.StatusChanges);
        Assert.Equal(TaskItemStatus.ToDo, change.FromStatus);
        Assert.Equal(TaskItemStatus.InProgress, change.ToStatus);
        Assert.Equal(Manager.Id, change.ChangedByUserId);
        Assert.Equal(Now, change.ChangedAt);
    }

    private static TaskItem NewTask(TaskItemStatus status = TaskItemStatus.ToDo)
    {
        var task = new TaskItem("Görev", Assignee.Id, TaskPriority.Medium, new DateOnly(2026, 2, 1), Now);
        while (task.Status < status)
            task.ChangeStatus(task.Status + 1, Assignee, 0, Now);
        return task;
    }

    private static void AssertRejected(string code, Action action) =>
        Assert.Equal(code, Assert.Throws<AppException>(action).Code);
}
