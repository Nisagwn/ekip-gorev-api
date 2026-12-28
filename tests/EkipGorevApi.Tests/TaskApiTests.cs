using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EkipGorevApi.Contracts;
using EkipGorevApi.Domain;

namespace EkipGorevApi.Tests;

/// <summary>Kuralların HTTP ve veritabanıyla birlikte de geçerli olduğunu sınar.</summary>
public class TaskApiTests : ApiTest
{
    [Theory]
    [InlineData(null)]
    [InlineData("99")]
    [InlineData("mehmet")]
    public async Task Request_without_a_known_user_is_rejected(string? userId)
    {
        var client = Factory.CreateClient();
        if (userId is not null)
            client.DefaultRequestHeaders.Add("X-User-Id", userId);

        var response = await client.GetAsync("/api/tasks");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Fourth_active_task_cannot_be_started()
    {
        for (var i = 0; i < 3; i++)
            await CreateTaskAsync(Mehmet, TaskItemStatus.InProgress);
        var fourth = await CreateTaskAsync(Mehmet);

        var response = await ChangeStatusAsync(ClientFor(Mehmet), fourth.Id, TaskItemStatus.InProgress);

        await AssertProblemAsync(response, HttpStatusCode.Conflict, "active_task_limit_reached");
    }

    [Fact]
    public async Task Limit_cannot_be_bypassed_by_reassigning_an_active_task()
    {
        for (var i = 0; i < 3; i++)
            await CreateTaskAsync(Mehmet, TaskItemStatus.InProgress);
        var zeynepsTask = await CreateTaskAsync(Zeynep, TaskItemStatus.InProgress);

        var response = await ClientFor(Ayse).PutAsJsonAsync($"/api/tasks/{zeynepsTask.Id}", TaskBody(Mehmet));

        await AssertProblemAsync(response, HttpStatusCode.Conflict, "active_task_limit_reached");
        var unchanged = await ClientFor(Ayse).GetFromJsonAsync<TaskResponse>($"/api/tasks/{zeynepsTask.Id}", Json);
        Assert.Equal(Zeynep, unchanged!.AssigneeId);
    }

    [Fact]
    public async Task Reassigning_returns_the_new_assignee()
    {
        var task = await CreateTaskAsync(Mehmet);

        var response = await ClientFor(Can).PutAsJsonAsync($"/api/tasks/{task.Id}", TaskBody(Zeynep));

        Assert.Equal("Zeynep", (await ReadAsync<TaskResponse>(response)).AssigneeName);
    }

    /// <summary>Vaka metnindeki düşünme sorusu: sınırda bir yer varken istekler aynı anda gelir.</summary>
    [Fact]
    public async Task Concurrent_starts_cannot_exceed_the_limit()
    {
        for (var i = 0; i < 2; i++)
            await CreateTaskAsync(Mehmet, TaskItemStatus.InProgress);
        var waiting = new List<TaskResponse>();
        for (var i = 0; i < 8; i++)
            waiting.Add(await CreateTaskAsync(Mehmet));

        var responses = await Task.WhenAll(waiting.Select((task, i) =>
            ChangeStatusAsync(ClientFor(i % 2 == 0 ? Mehmet : Ayse), task.Id, TaskItemStatus.InProgress)));

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.OK);
        Assert.Equal(7, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
    }

    [Fact]
    public async Task Task_is_completed_only_after_its_subtasks()
    {
        var task = await CreateTaskAsync(Mehmet, TaskItemStatus.InProgress);
        var client = ClientFor(Mehmet);
        var added = await client.PostAsJsonAsync($"/api/tasks/{task.Id}/subtasks", new { title = "Test yaz" });
        Assert.Equal(HttpStatusCode.Created, added.StatusCode);
        var subTask = await ReadAsync<SubTaskResponse>(added);

        var rejected = await ChangeStatusAsync(client, task.Id, TaskItemStatus.Done);
        await AssertProblemAsync(rejected, HttpStatusCode.Conflict, "open_subtasks");

        await client.PostAsync($"/api/tasks/{task.Id}/subtasks/{subTask.Id}/complete", null);
        var accepted = await ChangeStatusAsync(client, task.Id, TaskItemStatus.Done);
        Assert.Equal(HttpStatusCode.OK, accepted.StatusCode);
    }

    [Fact]
    public async Task Another_member_cannot_change_status()
    {
        var task = await CreateTaskAsync(Mehmet);

        var response = await ChangeStatusAsync(ClientFor(Zeynep), task.Id, TaskItemStatus.InProgress);

        await AssertProblemAsync(response, HttpStatusCode.Forbidden, "status_change_forbidden");
    }

    [Fact]
    public async Task History_shows_who_changed_what()
    {
        var task = await CreateTaskAsync(Mehmet, TaskItemStatus.InProgress);
        await ChangeStatusAsync(ClientFor(Mehmet), task.Id, TaskItemStatus.Done);

        var history = await ClientFor(Can)
            .GetFromJsonAsync<List<StatusChangeResponse>>($"/api/tasks/{task.Id}/history", Json);

        Assert.Collection(history!,
            first => Assert.Equal(
                (TaskItemStatus.ToDo, TaskItemStatus.InProgress, "Ayşe"),
                (first.FromStatus, first.ToStatus, first.ChangedByUserName)),
            second => Assert.Equal(
                (TaskItemStatus.InProgress, TaskItemStatus.Done, "Mehmet"),
                (second.FromStatus, second.ToStatus, second.ChangedByUserName)));
    }

    [Fact]
    public async Task Status_cannot_be_changed_through_the_general_update()
    {
        var task = await CreateTaskAsync(Mehmet);

        var response = await ClientFor(Mehmet).PutAsJsonAsync($"/api/tasks/{task.Id}",
            new { title = "Görev", assigneeId = Mehmet, priority = "Low", dueDate = "2030-01-01", status = "Done" });

        await AssertProblemAsync(response, HttpStatusCode.BadRequest, "validation_error");
    }

    [Fact]
    public async Task List_is_filtered_and_paged()
    {
        for (var i = 0; i < 3; i++)
            await CreateTaskAsync(Mehmet);
        await CreateTaskAsync(Mehmet, TaskItemStatus.InProgress);
        await CreateTaskAsync(Zeynep);

        var page = await ClientFor(Ayse).GetFromJsonAsync<PagedResponse<TaskSummaryResponse>>(
            $"/api/tasks?status=ToDo&assigneeId={Mehmet}&page=2&pageSize=2", Json);

        Assert.Equal(3, page!.TotalCount);
        var item = Assert.Single(page.Items);
        Assert.Equal((TaskItemStatus.ToDo, Mehmet), (item.Status, item.AssigneeId));
    }

    [Fact]
    public async Task Deleted_task_is_no_longer_found()
    {
        var task = await CreateTaskAsync(Mehmet, TaskItemStatus.InProgress);
        var client = ClientFor(Zeynep);

        var deleted = await client.DeleteAsync($"/api/tasks/{task.Id}");

        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        await AssertProblemAsync(await client.GetAsync($"/api/tasks/{task.Id}"), HttpStatusCode.NotFound, "task_not_found");
    }

    private static async Task AssertProblemAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(code, problem.GetProperty("code").GetString());
    }
}
