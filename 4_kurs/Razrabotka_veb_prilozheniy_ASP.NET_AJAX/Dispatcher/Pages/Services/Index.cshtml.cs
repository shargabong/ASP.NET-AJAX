using System.ComponentModel.DataAnnotations;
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

    public async Task OnGetAsync()
    {
        CanManage = User.IsInRole(AppRoles.Admin);

        Services = await _db.Services
            .AsNoTracking()
            .Include(s => s.Owner)
            .Include(s => s.Incidents)
            .OrderBy(s => s.Name)
            .ToListAsync();
    }
}
