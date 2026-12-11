using Dispatcher.DTOs;
using Dispatcher.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dispatcher.Controllers.V1;

[ApiController]
[Route("api/v{version:apiVersion}/incidents")]
[ApiVersion("1.0")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public class IncidentsController : ControllerBase
{
    private readonly IncidentApiService _service;

    public IncidentsController(IncidentApiService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<List<IncidentListItemDto>>> GetAll()
    {
        return Ok(await _service.ListAsync(User));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<IncidentDto>> GetById(int id)
    {
        var dto = await _service.GetAsync(User, id);
        return dto == null ? NotFound() : Ok(dto);
    }

    [HttpPost]
    public async Task<ActionResult<IncidentDto>> Create([FromBody] CreateIncidentDto dto)
    {
        var (result, error) = await _service.CreateAsync(User, dto);
        if (error != null)
        {
            return Problem(detail: error, statusCode: StatusCodes.Status400BadRequest, title: "Невалидные данные");
        }

        return CreatedAtAction(nameof(GetById), new { id = result!.Id, version = "1" }, result);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<IncidentDto>> Update(int id, [FromBody] UpdateIncidentDto dto)
    {
        var (result, error, forbidden) = await _service.UpdateAsync(User, id, dto);
        return ApiResults.ToActionResult(this, result, error, forbidden);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var (deleted, forbidden) = await _service.DeleteAsync(User, id);
        return ApiResults.ToDeleteResult(this, deleted, forbidden);
    }
}
