using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using EkipGorevApi.Contracts;
using EkipGorevApi.Domain;
using EkipGorevApi.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;

namespace EkipGorevApi.Tests;

/// <summary>API'yi gerçek bir SQLite dosyasıyla ayağa kaldırır. Her test kendi boş veritabanını kullanır.</summary>
public abstract class ApiTest : IDisposable
{
    protected const int Ayse = 1, Mehmet = 2, Zeynep = 3, Can = 4;

    protected static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly string _databasePath = Path.Combine(Path.GetTempPath(), $"ekipgorev-test-{Guid.NewGuid()}.db");
    private readonly string _connectionString;

    protected WebApplicationFactory<Program> Factory { get; }

    protected ApiTest()
    {
        _connectionString = $"Data Source={_databasePath}";
        Factory = new WebApplicationFactory<Program>().WithWebHostBuilder(host =>
            host
                .UseSetting("ConnectionStrings:Default", _connectionString)
                .ConfigureTestServices(ConfigureServices));
    }

    protected virtual void ConfigureServices(IServiceCollection services)
    {
    }

    protected HttpClient ClientFor(int userId)
    {
        var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Add(CurrentUserMiddleware.HeaderName, userId.ToString());
        return client;
    }

    protected async Task<TaskResponse> CreateTaskAsync(int assigneeId, TaskItemStatus status = TaskItemStatus.ToDo)
    {
        var manager = ClientFor(Ayse);
        var response = await manager.PostAsJsonAsync("/api/tasks", TaskBody(assigneeId));
        response.EnsureSuccessStatusCode();
        var task = await ReadAsync<TaskResponse>(response);

        while (task.Status < status)
        {
            response = await ChangeStatusAsync(manager, task.Id, task.Status + 1);
            response.EnsureSuccessStatusCode();
            task = await ReadAsync<TaskResponse>(response);
        }

        return task;
    }

    protected static object TaskBody(int assigneeId) =>
        new { title = "Görev", assigneeId, priority = "Medium", dueDate = "2030-01-01" };

    protected static Task<HttpResponseMessage> ChangeStatusAsync(HttpClient client, int taskId, TaskItemStatus status) =>
        client.PutAsJsonAsync($"/api/tasks/{taskId}/status", new { status = status.ToString() });

    protected static async Task<T> ReadAsync<T>(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<T>(Json))!;

    public void Dispose()
    {
        Factory.Dispose();
        using (var connection = new SqliteConnection(_connectionString))
            SqliteConnection.ClearPool(connection);
        File.Delete(_databasePath);
        GC.SuppressFinalize(this);
    }
}
