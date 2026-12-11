using System.Security.Claims;
using Dispatcher.Authorization;
using Dispatcher.Data;
using Dispatcher.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Dispatcher.Services;

public class DashboardSummary
{
    public int Open { get; set; }
    public int InProgress { get; set; }
    public int Critical { get; set; }
    public int Total { get; set; }
    public List<Incident> Recent { get; set; } = new();
}

public class DashboardService
{
    private readonly AppDbContext _db;
    private readonly UserManager<AppUser> _userManager;

    public DashboardService(AppDbContext db, UserManager<AppUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<DashboardSummary> GetSummaryAsync(ClaimsPrincipal user)
    {
        var query = ScopedIncidents(user);

        return new DashboardSummary
        {
            Open = await query.CountAsync(i => i.Status == IncidentStatus.Open),
            InProgress = await query.CountAsync(i => i.Status == IncidentStatus.InProgress),
            Critical = await query.CountAsync(i => i.Priority == IncidentPriority.Critical
                && (i.Status == IncidentStatus.Open || i.Status == IncidentStatus.InProgress)),
            Total = await query.CountAsync(),
            Recent = await query
                .Include(i => i.Service)
                .Include(i => i.CreatedBy)
                .OrderByDescending(i => i.CreatedAt)
                .Take(5)
                .ToListAsync()
        };
    }

    private IQueryable<Incident> ScopedIncidents(ClaimsPrincipal user)
    {
        var query = _db.Incidents.AsNoTracking();

        if (!user.IsInRole(AppRoles.Admin))
        {
            var userId = _userManager.GetUserId(user);
            query = query.Where(i => i.CreatedById == userId || i.Service!.OwnerId == userId);
        }

        return query;
    }
}
