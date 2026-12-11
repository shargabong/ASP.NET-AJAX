using Dispatcher.Data;
using Dispatcher.Models;
using Dispatcher.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Dispatcher.Pages.Admin;

[Authorize(Roles = AppRoles.Admin)]
public class UsersModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly UserManager<AppUser> _userManager;

    public UsersModel(AppDbContext db, UserManager<AppUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public List<UserRow> Users { get; private set; } = new();

    public class UserRow
    {
        public AppUser User { get; set; } = default!;
        public List<string> Roles { get; set; } = new();
        public int IncidentCount { get; set; }
    }

    public async Task OnGetAsync()
    {
        var users = await _db.Users.AsNoTracking().OrderBy(u => u.FullName).ToListAsync();
        var counts = await _db.Incidents
            .GroupBy(i => i.CreatedById)
            .Select(g => new { UserId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.UserId, x => x.Count);

        foreach (var user in users)
        {
            Users.Add(new UserRow
            {
                User = user,
                Roles = (await _userManager.GetRolesAsync(user)).ToList(),
                IncidentCount = counts.TryGetValue(user.Id, out var count) ? count : 0
            });
        }
    }
}
