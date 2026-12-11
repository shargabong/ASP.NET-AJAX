using Dispatcher.Data;
using Dispatcher.DTOs;
using Dispatcher.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dispatcher.Controllers;

[ApiController]
[Route("api/services")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public class ServicesApiController : ControllerBase
{
    private readonly ServiceDirectory _directory;

    public ServicesApiController(ServiceDirectory directory)
    {
        _directory = directory;
    }

    public class ServiceDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string? OwnerName { get; set; }
    }

    [HttpGet]
    public async Task<ActionResult<List<ServiceDto>>> GetAll()
    {
        var services = await _directory.ListAsync();
        return Ok(services.Select(s => new ServiceDto
        {
            Id = s.Id,
            Name = s.Name,
            Description = s.Description,
            OwnerName = s.Owner?.FullName
        }).ToList());
    }
}
