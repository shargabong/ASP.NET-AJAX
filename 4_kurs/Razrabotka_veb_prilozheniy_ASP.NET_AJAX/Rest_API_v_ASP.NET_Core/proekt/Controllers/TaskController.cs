using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using TaskFlowApi.Entities;
using TaskStatus = TaskFlowApi.Entities.TaskStatus;

namespace TaskFlowApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TasksController : ControllerBase
{
    private static readonly List<TaskItem> Tasks = new();
    private static int _nextId = 1;

    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(IEnumerable<TaskItem>))]
    public ActionResult<IEnumerable<TaskItem>> GetAll() => Ok(Tasks);

    [HttpGet("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(TaskItem))]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public ActionResult<TaskItem> GetById(int id)
    {
        var task = Tasks.FirstOrDefault(t => t.Id == id);
        return task == null ? NotFound() : Ok(task);
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created, Type = typeof(TaskItem))]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public ActionResult<TaskItem> Create([FromBody] TaskItem task)
    {
        if (task.Status == null) task.Status = TaskStatus.ToDo;

        task.Id = _nextId++;
        task.CreatedAt = DateTime.UtcNow;
        Tasks.Add(task);
        return CreatedAtAction(nameof(GetById), new { id = task.Id }, task);
    }

    [HttpPut("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult Update(int id, [FromBody] TaskItem updatedTask)
    {
        if (updatedTask.Status == null)
        {
            ModelState.AddModelError("Status", "The Status field is required.");
            return BadRequest(ModelState);
        }

        var task = Tasks.FirstOrDefault(t => t.Id == id);
        if (task == null) return NotFound();

        task.Title = updatedTask.Title;
        task.Description = updatedTask.Description;
        task.Status = updatedTask.Status;
        task.AssignedToId = updatedTask.AssignedToId;
        task.DueDate = updatedTask.DueDate;
        task.ProjectId = updatedTask.ProjectId;
        return NoContent();
    }

    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult Delete(int id)
    {
        var task = Tasks.FirstOrDefault(t => t.Id == id);
        if (task == null) return NotFound();

        Tasks.Remove(task);
        return NoContent();
    }
}
