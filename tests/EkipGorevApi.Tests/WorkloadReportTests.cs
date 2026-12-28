using System.Net.Http.Json;
using EkipGorevApi.Contracts;
using EkipGorevApi.Data;
using EkipGorevApi.Domain;
using Microsoft.Extensions.DependencyInjection;

namespace EkipGorevApi.Tests;

public class WorkloadReportTests : ApiTest
{
    private static readonly DateTime Now = DateTime.UtcNow;
    private static readonly DateOnly Today = DateOnly.FromDateTime(Now);
    private static readonly User MehmetUser = new() { Id = Mehmet, Name = "Mehmet" };

    [Fact]
    public async Task Report_counts_open_and_overdue_tasks_and_averages_recent_completions()
    {
        await SaveAsync(
            OpenTask(dueDate: Today.AddDays(-1)),
            OpenTask(dueDate: Today),
            StartedTask(dueDate: Today.AddDays(-1)),
            // Ortalamaya girer: 2 ve 4 saat. Son tarihleri geçmiş ama Done oldukları için gecikmiş sayılmaz.
            CompletedTask(completedAt: Now.AddDays(-1), hours: 2),
            CompletedTask(completedAt: Now.AddDays(-29), hours: 4),
            // 30 günden eski olduğu için ortalamaya girmez.
            CompletedTask(completedAt: Now.AddDays(-31), hours: 100));

        var report = await ClientFor(Ayse).GetFromJsonAsync<List<WorkloadResponse>>("/api/reports/workload", Json);

        Assert.Equal(
            [
                new WorkloadResponse(Ayse, "Ayşe", 0, 0, null),
                new WorkloadResponse(Mehmet, "Mehmet", 3, 2, 3),
                new WorkloadResponse(Zeynep, "Zeynep", 0, 0, null),
                new WorkloadResponse(Can, "Can", 0, 0, null)
            ],
            report!);
    }

    private static TaskItem OpenTask(DateOnly dueDate) =>
        new("Görev", Mehmet, TaskPriority.Medium, dueDate, Now.AddDays(-60));

    private static TaskItem StartedTask(DateOnly dueDate, DateTime? startedAt = null)
    {
        var task = OpenTask(dueDate);
        task.ChangeStatus(TaskItemStatus.InProgress, MehmetUser, 0, startedAt ?? Now);
        return task;
    }

    private static TaskItem CompletedTask(DateTime completedAt, int hours)
    {
        var task = StartedTask(Today.AddDays(-40), completedAt.AddHours(-hours));
        task.ChangeStatus(TaskItemStatus.Done, MehmetUser, 0, completedAt);
        return task;
    }

    private async Task SaveAsync(params TaskItem[] tasks)
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Tasks.AddRange(tasks);
        await db.SaveChangesAsync();
    }
}
