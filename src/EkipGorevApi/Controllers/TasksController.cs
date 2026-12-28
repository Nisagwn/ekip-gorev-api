using EkipGorevApi.Contracts;
using EkipGorevApi.Domain;
using EkipGorevApi.Services;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;

namespace EkipGorevApi.Controllers;

[ApiController]
[Route("api/tasks")]
public class TasksController(TaskService tasks) : ControllerBase
{
    [HttpGet]
    public Task<PagedResponse<TaskSummaryResponse>> List([FromQuery] TaskListQuery query) => tasks.ListAsync(query);

    [HttpGet("{id:int}")]
    public Task<TaskResponse> Get(int id) => tasks.GetAsync(id);

    [HttpPost]
    [ProducesResponseType<TaskResponse>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(SaveTaskRequest request)
    {
        var task = await tasks.CreateAsync(request);
        return CreatedAtAction(nameof(Get), new { id = task.Id }, task);
    }

    [HttpPut("{id:int}")]
    public Task<TaskResponse> Update(int id, SaveTaskRequest request) => tasks.UpdateAsync(id, request);

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(int id)
    {
        await tasks.DeleteAsync(id);
        return NoContent();
    }

    [HttpPut("{id:int}/status")]
    public Task<TaskResponse> ChangeStatus(int id, ChangeStatusRequest request) =>
        tasks.ChangeStatusAsync(id, request.Status!.Value, HttpContext.Features.GetRequiredFeature<User>());

    [HttpGet("{id:int}/history")]
    public Task<List<StatusChangeResponse>> GetHistory(int id) => tasks.GetHistoryAsync(id);

    [HttpPost("{id:int}/subtasks")]
    [ProducesResponseType<SubTaskResponse>(StatusCodes.Status201Created)]
    public async Task<IActionResult> AddSubTask(int id, AddSubTaskRequest request)
    {
        var subTask = await tasks.AddSubTaskAsync(id, request.Title);
        return CreatedAtAction(nameof(Get), new { id }, subTask);
    }

    [HttpPost("{id:int}/subtasks/{subTaskId:int}/complete")]
    public Task<SubTaskResponse> CompleteSubTask(int id, int subTaskId) => tasks.CompleteSubTaskAsync(id, subTaskId);
}
