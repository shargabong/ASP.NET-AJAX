using Dispatcher.Data;
using Microsoft.EntityFrameworkCore;

namespace Dispatcher.Services;

public class DashboardSnapshot
{
    public int ServiceCount { get; set; }
    public int IncidentCount { get; set; }
    public int UserCount { get; set; }
}

public class PublicStatsService
{
    private readonly AppDbContext _db;

    public PublicStatsService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<DashboardSnapshot> GetAsync()
    {
        return new DashboardSnapshot
        {
            ServiceCount = await _db.Services.CountAsync(),
            IncidentCount = await _db.Incidents.CountAsync(),
            UserCount = await _db.Users.CountAsync()
        };
    }
}
