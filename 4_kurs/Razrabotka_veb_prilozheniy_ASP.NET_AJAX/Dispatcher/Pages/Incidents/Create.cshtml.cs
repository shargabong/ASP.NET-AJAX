using System.ComponentModel.DataAnnotations;
using Dispatcher.Data;
using Dispatcher.Infrastructure;
using Dispatcher.Models;
using Dispatcher.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Dispatcher.Pages.Incidents;

[Authorize]
public class CreateModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly UserManager<AppUser> _userManager;
    private readonly IncidentEventsService _events;

    public CreateModel(AppDbContext db, UserManager<AppUser> userManager, IncidentEventsService events)
    {
        _db = db;
        _userManager = userManager;
        _events = events;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public SelectList Services { get; private set; } = default!;
    public List<Tag> Tags { get; private set; } = new();

    public class InputModel
    {
        [Required(ErrorMessage = "Заполните заголовок")]
        [StringLength(150, MinimumLength = 3, ErrorMessage = "От 3 до 150 символов")]
        [Display(Name = "Заголовок")]
        public string Title { get; set; } = string.Empty;

        [StringLength(2000, ErrorMessage = "Не длиннее 2000 символов")]
        [Display(Name = "Описание")]
        public string? Description { get; set; } = string.Empty;

        [Required(ErrorMessage = "Выберите сервис")]
        [Display(Name = "Сервис")]
        public int ServiceId { get; set; }

        [Display(Name = "Приоритет")]
        public IncidentPriority Priority { get; set; } = IncidentPriority.Medium;

        [Display(Name = "Теги")]
        public List<int> TagIds { get; set; } = new();
    }

    public async Task OnGetAsync()
    {
        await LoadListsAsync();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            await LoadListsAsync();
            return Page();
        }

        var service = await _db.Services.FirstOrDefaultAsync(s => s.Id == Input.ServiceId);
        if (service == null)
        {
            ModelState.AddModelError(nameof(Input.ServiceId), "Выберите существующий сервис");
            await LoadListsAsync();
            return Page();
        }

        var userId = _userManager.GetUserId(User)!;
        var incident = new Incident
        {
            Title = Input.Title.Trim(),
            Description = (Input.Description ?? string.Empty).Trim(),
            ServiceId = service.Id,
            Priority = Input.Priority,
            Status = IncidentStatus.Open,
            CreatedById = userId,
            CreatedAt = LocalTime.Now
        };

        await AddTagsAsync(incident, Input.TagIds);

        _db.Incidents.Add(incident);
        await _db.SaveChangesAsync();

        if (service.OwnerId != userId)
        {
            _db.Notifications.Add(new Notification
            {
                UserId = service.OwnerId,
                IncidentId = incident.Id,
                Message = incident.Priority == IncidentPriority.Critical
                    ? $"Новый критичный инцидент: {incident.Title}"
                    : $"Новый инцидент: {incident.Title}",
                CreatedAt = LocalTime.Now
            });
            await _db.SaveChangesAsync();
        }

        incident.Service = service;
        await _events.IncidentCreatedAsync(incident);

        TempData["Flash"] = "Инцидент создан.";
        return RedirectToPage("/Incidents/Details", new { id = incident.Id });
    }

    private async Task AddTagsAsync(Incident incident, List<int> tagIds)
    {
        if (tagIds.Count == 0)
        {
            return;
        }

        var validTagIds = await _db.Tags
            .Where(t => tagIds.Contains(t.Id))
            .Select(t => t.Id)
            .ToListAsync();

        foreach (var tagId in validTagIds)
        {
            incident.IncidentTags.Add(new IncidentTag { TagId = tagId });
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
