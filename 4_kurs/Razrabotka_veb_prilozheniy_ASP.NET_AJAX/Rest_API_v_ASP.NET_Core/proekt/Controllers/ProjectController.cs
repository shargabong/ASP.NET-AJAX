using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using TaskFlowApi.Entities;

namespace TaskFlowApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProjectsController : ControllerBase
{
    private static readonly List<Project> Projects = new();
    private static int _nextId = 1;

    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(IEnumerable<Project>))]
    public ActionResult<IEnumerable<Project>> GetAll() => Ok(Projects);

    [HttpGet("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(Project))]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public ActionResult<Project> GetById(int id)
    {
        var project = Projects.FirstOrDefault(p => p.Id == id);
        return project == null ? NotFound() : Ok(project);
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created, Type = typeof(Project))]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public ActionResult<Project> Create([FromBody] Project project)
    {
        project.Id = _nextId++;
        project.CreatedAt = DateTime.UtcNow;
        Projects.Add(project);
        return CreatedAtAction(nameof(GetById), new { id = project.Id }, project);
    }

    [HttpPut("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult Update(int id, [FromBody] Project updatedProject)
    {
        var project = Projects.FirstOrDefault(p => p.Id == id);
        if (project == null) return NotFound();

        project.Name = updatedProject.Name;
        project.Description = updatedProject.Description;
        return NoContent();
    }

    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult Delete(int id)
    {
        var project = Projects.FirstOrDefault(p => p.Id == id);
        if (project == null) return NotFound();

        Projects.Remove(project);
        return NoContent();
    }
}
