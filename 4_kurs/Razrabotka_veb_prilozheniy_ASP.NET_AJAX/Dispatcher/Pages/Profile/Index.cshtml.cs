using Dispatcher.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Dispatcher.Pages.Profile;

[Authorize]
public class IndexModel : PageModel
{
    private readonly UserManager<AppUser> _userManager;

    public IndexModel(UserManager<AppUser> userManager)
    {
        _userManager = userManager;
    }

    public AppUser UserProfile { get; private set; } = default!;
    public List<string> Roles { get; private set; } = new();

    public async Task OnGetAsync()
    {
        UserProfile = await _userManager.GetUserAsync(User) ?? throw new InvalidOperationException("Пользователь не найден");
        Roles = (await _userManager.GetRolesAsync(UserProfile)).ToList();
    }
}
