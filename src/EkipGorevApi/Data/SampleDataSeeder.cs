using EkipGorevApi.Domain;
using Microsoft.EntityFrameworkCore;

namespace EkipGorevApi.Data;

/// <summary>Raporu büyük veriyle denemek için son bir yıla yayılmış rastgele görevler ekler.</summary>
public static class SampleDataSeeder
{
    public static async Task SeedAsync(AppDbContext db, int taskCount, DateTime now)
    {
        // Sabit tohum: her çalıştırma aynı dağılımı üretir, ölçümler karşılaştırılabilir kalır.
        var random = new Random(42);
        var users = await db.Users.ToListAsync();

        for (var i = 1; i <= taskCount; i++)
            db.Tasks.Add(CreateTask(i, users[random.Next(users.Count)], random, now));

        await db.SaveChangesAsync();
    }

    private static TaskItem CreateTask(int number, User assignee, Random random, DateTime now)
    {
        var createdAt = now.AddDays(-365 * random.NextDouble());
        var startedAt = createdAt.AddHours(1 + 72 * random.NextDouble());
        var completedAt = startedAt.AddHours(1 + 120 * random.NextDouble());
        var dueDate = DateOnly.FromDateTime(createdAt).AddDays(random.Next(3, 60));
        var priority = (TaskPriority)random.Next(3);

        var task = new TaskItem($"Örnek görev {number}", assignee.Id, priority, dueDate, createdAt);

        // Yaklaşık %80 başlamış, onların da %85'i tamamlanmış. Örnek veri aktif görev sınırına uymak
        // zorunda olmadığı için sayı 0 verilir; geçmiş kayıtları yine normal yoldan oluşur.
        if (random.NextDouble() < 0.80 && startedAt < now)
        {
            task.ChangeStatus(TaskItemStatus.InProgress, assignee, otherActiveTaskCount: 0, startedAt);
            if (random.NextDouble() < 0.85 && completedAt < now)
                task.ChangeStatus(TaskItemStatus.Done, assignee, otherActiveTaskCount: 0, completedAt);
        }

        return task;
    }
}
