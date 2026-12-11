using Dispatcher.Authorization;
using Dispatcher.Data;
using Dispatcher.Infrastructure;
using Dispatcher.Models;
using Dispatcher.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Dispatcher.Pages.Incidents;

[Authorize]
public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly IAuthorizationService _authorization;
    private readonly DashboardService _dashboard;

    public IndexModel(AppDbContext db, IAuthorizationService authorization, DashboardService dashboard)
    {
        _db = db;
        _authorization = authorization;
        _dashboard = dashboard;
    }

    public List<Incident> Incidents { get; private set; } = new();
    public List<Tag> AvailableTags { get; private set; } = new();
    public List<Service> Services { get; private set; } = new();

    public string? StatusFilter { get; private set; }
    public string? TagFilter { get; private set; }
    public int? ServiceFilter { get; private set; }

    public async Task OnGetAsync(string? status, string? tag, int? serviceId)
    {
        StatusFilter = status;
        TagFilter = tag;
        ServiceFilter = serviceId;

        var query = _db.Incidents
            .AsNoTracking()
            .Include(i => i.Service)
            .Include(i => i.CreatedBy)
            .Include(i => i.IncidentTags).ThenInclude(it => it.Tag)
            .AsQueryable();

        // Не админ видит только свои инциденты и инциденты своих сервисов
        if (!User.IsInRole(AppRoles.Admin))
        {
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            query = query.Where(i => i.CreatedById == userId || i.Service!.OwnerId == userId);
        }

        if (Enum.TryParse<IncidentStatus>(status, out var statusValue))
        {
            query = query.Where(i => i.Status == statusValue);
        }

        if (!string.IsNullOrEmpty(tag))
        {
            query = query.Where(i => i.IncidentTags.Any(it => it.Tag!.Name == tag));
        }

        if (serviceId is > 0)
        {
            query = query.Where(i => i.ServiceId == serviceId.Value);
        }

        Incidents = await query
            .OrderByDescending(i => i.CreatedAt)
            .ToListAsync();

        AvailableTags = await _db.Tags.AsNoTracking().OrderBy(t => t.Name).ToListAsync();
        Services = await _db.Services.AsNoTracking().OrderBy(s => s.Name).ToListAsync();
    }

    public async Task<bool> CanEditAsync(Incident incident)
    {
        var result = await _authorization.AuthorizeAsync(User, incident, AppPolicies.IncidentOwner);
        return result.Succeeded;
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        if (!await AjaxAntiforgery.IsValidAsync(HttpContext))
        {
            return BadRequest(new { error = "Недействительный CSRF-токен." });
        }

        var incident = await LoadAsync(id);
        if (incident == null)
        {
            return NotFound(new { error = "Инцидент не найден." });
        }

        if (!await CanEditAsync(incident))
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { error = "Нет прав на удаление." });
        }

        _db.Incidents.Remove(incident);
        await _db.SaveChangesAsync();
        return new JsonResult(new { deleted = id });
    }

    // Каждый инцидент проверяем отдельно, чужие попадают в forbidden
    public async Task<IActionResult> OnPostDeleteManyAsync([FromBody] int[] ids)
    {
        if (!await AjaxAntiforgery.IsValidAsync(HttpContext))
        {
            return BadRequest(new { error = "Недействительный CSRF-токен." });
        }

        var deleted = new List<int>();
        var forbidden = new List<int>();

        foreach (var id in ids.Distinct())
        {
            var (incident, allowed) = await LoadForDeleteAsync(id);
            if (incident != null && allowed)
            {
                _db.Incidents.Remove(incident);
                deleted.Add(id);
            }
            else
            {
                forbidden.Add(id);
            }
        }

        await _db.SaveChangesAsync();
        return new JsonResult(new { deleted, forbidden });
    }

    public async Task<IActionResult> OnGetSummaryAsync()
    {
        var summary = await _dashboard.GetSummaryAsync(User);
        return new JsonResult(new
        {
            open = summary.Open,
            inProgress = summary.InProgress,
            critical = summary.Critical,
            total = summary.Total,
            recent = summary.Recent.Select(i => new
            {
                id = i.Id,
                title = i.Title,
                author = i.CreatedBy?.FullName,
                service = i.Service?.Name,
                status = i.Status.ToString(),
                statusText = IncidentLabels.Status(i.Status),
                statusCss = IncidentEventsMapping.StatusCss(i.Status),
                priorityText = IncidentLabels.Priority(i.Priority),
                priorityCss = IncidentEventsMapping.PriorityCss(i.Priority),
                when = LocalTime.ToLocalString(i.CreatedAt, "dd.MM HH:mm")
            })
        });
    }

    private async Task<Incident?> LoadAsync(int id)
    {
        return await _db.Incidents
            .Include(i => i.Service)
            .FirstOrDefaultAsync(i => i.Id == id);
    }

    private async Task<(Incident? Incident, bool Allowed)> LoadForDeleteAsync(int id)
    {
        var incident = await LoadAsync(id);
        if (incident == null)
        {
            return (null, false);
        }

        return (incident, await CanEditAsync(incident));
    }
}
