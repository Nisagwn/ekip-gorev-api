using EkipGorevApi.Contracts;
using EkipGorevApi.Data;
using Microsoft.EntityFrameworkCore;

namespace EkipGorevApi.Services;

public class WorkloadReportService(AppDbContext db, TimeProvider clock)
{
    private const int CompletionWindowDays = 30;

    /// <remarks>
    /// Tarih farkının ortalaması EF Core'un SQLite sağlayıcısında LINQ ile yazılamadığı için ham SQL kullanılır.
    /// İki alt sorgu birbirinden bağımsız indekslerle çalışır; tamamlanmış eski görevler hiç okunmaz.
    /// </remarks>
    public async Task<List<WorkloadResponse>> GetAsync()
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var today = DateOnly.FromDateTime(now);
        var completedSince = now.AddDays(-CompletionWindowDays);

        return await db.Database.SqlQuery<WorkloadResponse>($"""
            WITH OpenTasks AS (
                SELECT AssigneeId,
                       COUNT(*) AS OpenCount,
                       SUM(DueDate < {today}) AS OverdueCount
                FROM Tasks
                WHERE Status IN ('ToDo', 'InProgress')
                GROUP BY AssigneeId
            ),
            RecentlyCompleted AS (
                SELECT AssigneeId,
                       AVG(julianday(CompletedAt) - julianday(StartedAt)) * 24 AS AverageHours
                FROM Tasks
                WHERE CompletedAt >= {completedSince}
                GROUP BY AssigneeId
            )
            SELECT u.Id AS UserId,
                   u.Name AS UserName,
                   COALESCE(o.OpenCount, 0) AS OpenTaskCount,
                   COALESCE(o.OverdueCount, 0) AS OverdueTaskCount,
                   ROUND(c.AverageHours, 4) AS AverageCompletionHours
            FROM Users u
            LEFT JOIN OpenTasks o ON o.AssigneeId = u.Id
            LEFT JOIN RecentlyCompleted c ON c.AssigneeId = u.Id
            ORDER BY u.Id
            """).ToListAsync();
    }
}
