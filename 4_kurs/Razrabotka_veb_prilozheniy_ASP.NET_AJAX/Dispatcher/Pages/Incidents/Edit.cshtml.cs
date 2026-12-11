using System.ComponentModel.DataAnnotations;
using Dispatcher.Authorization;
using Dispatcher.Data;
using Dispatcher.Infrastructure;
using Dispatcher.Models;
using Dispatcher.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Dispatcher.Pages.Incidents;

[Authorize]
public class EditModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly IAuthorizationService _authorization;

    public EditModel(AppDbContext db, IAuthorizationService authorization)
    {
        _db = db;
        _authorization = authorization;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public SelectList Services { get; private set; } = default!;
    public List<Tag> Tags { get; private set; } = new();

    public int IncidentId { get; private set; }

    public class InputModel
    {
        [Required(ErrorMessage = "Заполните заголовок")]
        [StringLength(150, MinimumLength = 3, ErrorMessage = "От 3 до 150 символов")]
        [Display(Name = "Заголовок")]
        public string Title { get; set; } = string.Empty;

        [StringLength(2000, ErrorMessage = "Не длиннее 2000 символов")]
        [Display(Name = "Описание")]
        public string? Description { get; set; } = string.Empty;

        [Display(Name = "Сервис")]
        public int ServiceId { get; set; }

        [Display(Name = "Приоритет")]
        public IncidentPriority Priority { get; set; }

        [Display(Name = "Статус")]
        public IncidentStatus Status { get; set; }

        [Display(Name = "Теги")]
        public List<int> TagIds { get; set; } = new();
    }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var incident = await LoadAsync(id);
        if (incident is null)
        {
            return NotFound();
        }

        if (!await CanEditAsync(incident))
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        IncidentId = incident.Id;
        Input = new InputModel
        {
            Title = incident.Title,
            Description = incident.Description,
            ServiceId = incident.ServiceId,
            Priority = incident.Priority,
            Status = incident.Status,
            TagIds = incident.IncidentTags.Select(it => it.TagId).ToList()
        };

        await LoadListsAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        var incident = await LoadAsync(id);
        if (incident is null)
        {
            return NotFound();
        }

        if (!await CanEditAsync(incident))
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        IncidentId = incident.Id;

        if (!ModelState.IsValid)
        {
            await LoadListsAsync();
            return Page();
        }

        if (!await _db.Services.AnyAsync(s => s.Id == Input.ServiceId))
        {
            ModelState.AddModelError(nameof(Input.ServiceId), "Выберите существующий сервис");
            await LoadListsAsync();
            return Page();
        }

        incident.Title = Input.Title.Trim();
        incident.Description = (Input.Description ?? string.Empty).Trim();
        incident.ServiceId = Input.ServiceId;
        incident.Priority = Input.Priority;

        if (incident.Status != Input.Status)
        {
            // Дату решения ставим при переходе в Решён и сбрасываем при возврате
            incident.Status = Input.Status;
            incident.ResolvedAt = Input.Status is IncidentStatus.Resolved or IncidentStatus.Closed
                ? LocalTime.Now
                : null;
        }

        SyncTags(incident, Input.TagIds);

        await _db.SaveChangesAsync();

        TempData["Flash"] = "Инцидент обновлён.";
        return RedirectToPage("/Incidents/Details", new { id = incident.Id });
    }

    private async Task<Incident?> LoadAsync(int id)
    {
        return await _db.Incidents
            .Include(i => i.IncidentTags)
            .FirstOrDefaultAsync(i => i.Id == id);
    }

    private async Task<bool> CanEditAsync(Incident incident)
    {
        var auth = await _authorization.AuthorizeAsync(User, incident, AppPolicies.IncidentOwner);
        return auth.Succeeded;
    }

    private void SyncTags(Incident incident, List<int> tagIds)
    {
        var wanted = tagIds.Distinct().ToList();

        var toRemove = incident.IncidentTags.Where(it => !wanted.Contains(it.TagId)).ToList();
        _db.IncidentTags.RemoveRange(toRemove);

        foreach (var tagId in wanted.Where(id => incident.IncidentTags.All(it => it.TagId != id)))
        {
            incident.IncidentTags.Add(new IncidentTag { IncidentId = incident.Id, TagId = tagId });
        }
    }

    private async Task LoadListsAsync()
    {
        Services = new SelectList(
            await _db.Services.AsNoTracking().OrderBy(s => s.Name).ToListAsync(),
            nameof(Service.Id), nameof(Service.Name));
        Tags = await _db.Tags.AsNoTracking().OrderBy(t => t.Name).ToListAsync();
    }
}
