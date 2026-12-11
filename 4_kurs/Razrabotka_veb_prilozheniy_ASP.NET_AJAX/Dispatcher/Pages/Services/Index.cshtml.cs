using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Dispatcher.Data;
using Dispatcher.Models;
using Dispatcher.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Dispatcher.Pages.Services;

[Authorize]
public class IndexModel : PageModel
{
    private readonly AppDbContext _db;

    public IndexModel(AppDbContext db)
    {
        _db = db;
    }

    public List<Service> Services { get; private set; } = new();
    public bool CanManage { get; private set; }

    public int? FocusServiceId { get; set; }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    public async Task OnGetAsync()
    {
        CanManage = User.IsInRole(AppRoles.Admin);

        var me = UserId;

        Services = await _db.Services
            .AsNoTracking()
            .Include(s => s.Owner)
            .Include(s => s.Incidents)
            .OrderBy(s => s.Name)
            .ToListAsync();

        // Считаем только то, что пользователь реально увидит в списке,
        // иначе цифра на карточке не совпадёт с содержимым страницы.
        if (!CanManage)
        {
            foreach (var service in Services)
            {
                service.Incidents = service.Incidents
                    .Where(i => i.CreatedById == me || service.OwnerId == me)
                    .ToList();
            }
        }
    }
}
