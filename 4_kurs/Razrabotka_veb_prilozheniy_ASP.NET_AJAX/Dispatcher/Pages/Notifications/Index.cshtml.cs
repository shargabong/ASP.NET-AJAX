using Dispatcher.Data;
using Dispatcher.Models;
using Dispatcher.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Dispatcher.Pages.Notifications;

[Authorize]
public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly UserManager<AppUser> _userManager;

    public IndexModel(AppDbContext db, UserManager<AppUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public List<Notification> Items { get; private set; } = new();

    public async Task OnGetAsync()
    {
        var userId = _userManager.GetUserId(User)!;
        Items = await _db.Notifications
            .AsNoTracking()
            .Include(n => n.Incident)
            .Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreatedAt)
            .Take(50)
            .ToListAsync();
    }

    public async Task<IActionResult> OnPostMarkReadAsync(int id)
    {
        if (!await AjaxAntiforgery.IsValidAsync(HttpContext))
        {
            return new ObjectResult(new { error = "Недействительный CSRF-токен." }) { StatusCode = 400 };
        }

        var userId = _userManager.GetUserId(User)!;
        var notification = await _db.Notifications
            .FirstOrDefaultAsync(n => n.Id == id && n.UserId == userId);

        if (notification == null)
        {
            return new ObjectResult(new { error = "Уведомление не найдено." }) { StatusCode = 404 };
        }

        notification.IsRead = true;
        await _db.SaveChangesAsync();

        var unread = await _db.Notifications.CountAsync(n => n.UserId == userId && !n.IsRead);
        return new JsonResult(new { unread });
    }
}
