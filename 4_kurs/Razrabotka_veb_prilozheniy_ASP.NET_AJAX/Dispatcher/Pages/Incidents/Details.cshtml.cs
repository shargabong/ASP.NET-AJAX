using Dispatcher.Authorization;
using Dispatcher.Data;
using Dispatcher.Infrastructure;
using Dispatcher.Models;
using Dispatcher.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Dispatcher.Pages.Incidents;

[Authorize]
public class DetailsModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly IAuthorizationService _authorization;
    private readonly UserManager<AppUser> _userManager;
    private readonly IncidentEventsService _events;

    public DetailsModel(
        AppDbContext db,
        IAuthorizationService authorization,
        UserManager<AppUser> userManager,
        IncidentEventsService events)
    {
        _db = db;
        _authorization = authorization;
        _userManager = userManager;
        _events = events;
    }

    public Incident Incident { get; private set; } = default!;

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var incident = await _db.Incidents
            .Include(i => i.Service)
            .Include(i => i.CreatedBy)
            .Include(i => i.Comments).ThenInclude(c => c.Author)
            .Include(i => i.IncidentTags).ThenInclude(it => it.Tag)
            .FirstOrDefaultAsync(i => i.Id == id);

        if (incident == null)
        {
            return NotFound();
        }

        if (!await CanAccessAsync(incident))
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        Incident = incident;
        return Page();
    }

    public async Task<IActionResult> OnPostAddCommentAsync(int id, [FromBody] AddCommentRequest request)
    {
        if (!await AjaxAntiforgery.IsValidAsync(HttpContext))
        {
            return BadRequest(new { error = "Недействительный CSRF-токен." });
        }

        var incident = await LoadCommentTargetAsync(id);
        if (incident == null)
        {
            return NotFound(new { error = "Инцидент не найден или нет доступа." });
        }

        var text = (request?.Content ?? string.Empty).Trim();
        if (text.Length == 0)
        {
            return BadRequest(new { error = "Комментарий пустой." });
        }
        if (text.Length > 1000)
        {
            return BadRequest(new { error = "Комментарий слишком длинный (до 1000 символов)." });
        }

        var userId = _userManager.GetUserId(User)!;
        var user = await _userManager.GetUserAsync(User);

        var comment = new IncidentComment
        {
            IncidentId = incident.Id,
            AuthorId = userId,
            Content = text,
            CreatedAt = LocalTime.Now
        };
        _db.IncidentComments.Add(comment);
        await _db.SaveChangesAsync();

        await NotifyAsync(incident, userId, user?.FullName, text);

        await _events.CommentAddedAsync(incident, comment.Id, user?.FullName ?? "Кто-то", text);

        return new JsonResult(new
        {
            id = comment.Id,
            content = comment.Content,
            author = user?.FullName ?? "Аноним",
            createdAt = LocalTime.ToLocalString(comment.CreatedAt, "dd.MM HH:mm")
        });
    }

    // AJAX: только комментарии новее lastId
    public async Task<IActionResult> OnGetCommentsAsync(int id, int? lastId)
    {
        var incident = await LoadCommentTargetAsync(id);
        if (incident == null)
        {
            return NotFound(new { error = "Нет доступа." });
        }

        var query = _db.IncidentComments
            .AsNoTracking()
            .Where(c => c.IncidentId == id);

        if (lastId is > 0)
        {
            query = query.Where(c => c.Id > lastId.Value);
        }

        var comments = await query
            .Include(c => c.Author)
            .OrderBy(c => c.CreatedAt)
            .Select(c => new
            {
                id = c.Id,
                content = c.Content,
                author = c.Author!.FullName,
                createdAt = LocalTime.ToLocalString(c.CreatedAt, "dd.MM HH:mm")
            })
            .ToListAsync();

        return new JsonResult(comments);
    }

    // AJAX: сменить статус и пересчитать дату решения
    public async Task<IActionResult> OnPostChangeStatusAsync(int id, [FromBody] ChangeStatusRequest request)
    {
        if (!await AjaxAntiforgery.IsValidAsync(HttpContext))
        {
            return BadRequest(new { error = "Недействительный CSRF-токен." });
        }

        var incident = await LoadCommentTargetAsync(id);
        if (incident == null)
        {
            return NotFound(new { error = "Инцидент не найден или нет доступа." });
        }

        if (!Enum.TryParse<IncidentStatus>(request?.Status, out var status))
        {
            return BadRequest(new { error = "Неизвестный статус." });
        }

        incident.Status = status;
        incident.ResolvedAt = status is IncidentStatus.Resolved or IncidentStatus.Closed
            ? LocalTime.Now
            : null;
        await _db.SaveChangesAsync();

        await _events.StatusChangedAsync(incident, status);

        return new JsonResult(new
        {
            status = status.ToString(),
            statusText = IncidentLabels.Status(status),
            statusCss = IncidentEventsMapping.StatusCss(status),
            resolvedAt = incident.ResolvedAt is { } resolved
                ? LocalTime.ToLocalString(resolved, "dd.MM.yyyy HH:mm")
                : "нет"
        });
    }

    private async Task<Incident?> LoadCommentTargetAsync(int id)
    {
        var incident = await _db.Incidents
            .Include(i => i.Service)
            .FirstOrDefaultAsync(i => i.Id == id);

        if (incident == null)
        {
            return null;
        }

        return await CanAccessAsync(incident) ? incident : null;
    }

    private async Task<bool> CanAccessAsync(Incident incident)
    {
        var auth = await _authorization.AuthorizeAsync(User, incident, AppPolicies.IncidentOwner);
        return auth.Succeeded;
    }

    private async Task NotifyAsync(Incident incident, string userId, string? authorName, string text)
    {
        var recipients = new List<string>();

        if (!string.IsNullOrEmpty(incident.CreatedById) && incident.CreatedById != userId)
        {
            recipients.Add(incident.CreatedById);
        }

        if (incident.Service?.OwnerId is { Length: > 0 } ownerId
            && ownerId != userId
            && !recipients.Contains(ownerId))
        {
            recipients.Add(ownerId);
        }

        if (recipients.Count == 0)
        {
            return;
        }

        foreach (var recipientId in recipients)
        {
            _db.Notifications.Add(new Notification
            {
                UserId = recipientId,
                IncidentId = incident.Id,
                Message = $"Новый комментарий к «{incident.Title}» от {authorName}",
                CreatedAt = LocalTime.Now
            });
        }

        await _db.SaveChangesAsync();
    }
}

public class AddCommentRequest
{
    public string? Content { get; set; }
}

public class ChangeStatusRequest
{
    public string? Status { get; set; }
}
