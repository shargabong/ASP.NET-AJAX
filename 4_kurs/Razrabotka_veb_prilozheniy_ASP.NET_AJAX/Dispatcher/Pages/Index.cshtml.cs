using Dispatcher.Data;
using Dispatcher.Models;
using Dispatcher.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Dispatcher.Pages;

public class IndexModel : PageModel
{
    private readonly DashboardService _dashboardService;
    private readonly PublicStatsService _publicStatsService;
    private readonly AppDbContext _db;
    private readonly UserManager<AppUser> _userManager;

    public IndexModel(
        DashboardService dashboardService,
        PublicStatsService publicStatsService,
        AppDbContext db,
        UserManager<AppUser> userManager)
    {
        _dashboardService = dashboardService;
        _publicStatsService = publicStatsService;
        _db = db;
        _userManager = userManager;
    }

    public bool IsAuthenticated { get; private set; }
    public DashboardSummary? Summary { get; private set; }
    public DashboardSnapshot PublicStats { get; private set; } = new();
    public int UnreadNotifications { get; private set; }

    public string DisplayName { get; private set; } = string.Empty;

    public async Task OnGetAsync()
    {
        IsAuthenticated = User.Identity?.IsAuthenticated == true;

        if (!IsAuthenticated)
        {
            PublicStats = await _publicStatsService.GetAsync();
            return;
        }

        Summary = await _dashboardService.GetSummaryAsync(User);

        var currentUser = await _userManager.GetUserAsync(User);
        if (currentUser == null)
        {
            return;
        }

        DisplayName = string.IsNullOrWhiteSpace(currentUser.FullName)
            ? currentUser.Email ?? string.Empty
            : currentUser.FullName;

        UnreadNotifications = await _db.Notifications
            .CountAsync(n => n.UserId == currentUser.Id && !n.IsRead);
    }
}
