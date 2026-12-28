using System.Data.Common;
using System.Net;
using EkipGorevApi.Data;
using EkipGorevApi.Domain;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

namespace EkipGorevApi.Tests;

/// <summary>Vaka metnindeki düşünme sorusu: son boş yer için iki istek tam aynı anda gelir.</summary>
public class ConcurrencyTests : ApiTest
{
    private readonly DelayAfterCountInterceptor _delay = new();

    protected override void ConfigureServices(IServiceCollection services) =>
        services.ConfigureDbContext<AppDbContext>(options => options.AddInterceptors(_delay));

    [Fact]
    public async Task Concurrent_starts_cannot_exceed_the_limit()
    {
        for (var i = 0; i < 2; i++)
            await CreateTaskAsync(Mehmet, TaskItemStatus.InProgress);
        var taskA = await CreateTaskAsync(Mehmet);
        var taskB = await CreateTaskAsync(Mehmet);
        var mehmet = ClientFor(Mehmet);
        var ayse = ClientFor(Ayse);

        _delay.Enabled = true;
        var responses = await Task.WhenAll(
            Task.Run(() => ChangeStatusAsync(mehmet, taskA.Id, TaskItemStatus.InProgress)),
            Task.Run(() => ChangeStatusAsync(ayse, taskB.Id, TaskItemStatus.InProgress)));

        Assert.Equal(
            [HttpStatusCode.OK, HttpStatusCode.Conflict],
            responses.Select(r => r.StatusCode).Order());
    }

    /// <summary>
    /// Aktif görevler sayıldıktan sonra bekler. Transaction olmasaydı iki istek de bu sürede aynı sayıyı
    /// okur ve ikisi de başarılı olurdu; gecikme olmadan test bu hatayı yakalayamıyor.
    /// </summary>
    private class DelayAfterCountInterceptor : DbCommandInterceptor
    {
        public bool Enabled { get; set; }

        public override async ValueTask<DbDataReader> ReaderExecutedAsync(
            DbCommand command, CommandExecutedEventData eventData, DbDataReader result, CancellationToken cancellationToken)
        {
            if (Enabled && command.CommandText.Contains("COUNT(*)"))
                await Task.Delay(500, cancellationToken);
            return result;
        }
    }
}
