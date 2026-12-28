using EkipGorevApi.Contracts;
using EkipGorevApi.Data;
using Microsoft.EntityFrameworkCore;

namespace EkipGorevApi.Services;

public class WorkloadReportService(AppDbContext db, TimeProvider clock)
{
    private const int CompletionWindowDays = 30;

    /// <remarks>
    /// Tarih farkının ortalaması EF Core'un SQLite sağlayıcısında LINQ ile yazılamadığı için ham SQL kullanılır.
    /// Her alt sorgu kullanıcıya göre doğrudan indeksten okur; 30 günden eski tamamlanmış görevlere hiç bakılmaz.
    /// </remarks>
    public async Task<List<WorkloadResponse>> GetAsync()
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var today = DateOnly.FromDateTime(now);
        var completedSince = now.AddDays(-CompletionWindowDays);

        return await db.Database.SqlQuery<WorkloadResponse>($"""
            SELECT u.Id AS UserId,
                   u.Name AS UserName,
                   (SELECT COUNT(*)
                    FROM Tasks t
                    WHERE t.AssigneeId = u.Id
                      AND t.Status IN ('ToDo', 'InProgress')) AS OpenTaskCount,
                   (SELECT COUNT(*)
                    FROM Tasks t
                    WHERE t.AssigneeId = u.Id
                      AND t.Status IN ('ToDo', 'InProgress')
                      AND t.DueDate < {today}) AS OverdueTaskCount,
                   (SELECT ROUND(AVG(julianday(t.CompletedAt) - julianday(t.StartedAt)) * 24, 4)
                    FROM Tasks t
                    WHERE t.AssigneeId = u.Id
                      AND t.CompletedAt >= {completedSince}) AS AverageCompletionHours
            FROM Users u
            ORDER BY u.Id
            """).ToListAsync();
    }
}
