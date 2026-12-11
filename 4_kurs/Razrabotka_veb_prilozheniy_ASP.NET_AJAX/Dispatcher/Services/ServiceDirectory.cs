using Dispatcher.Data;
using Dispatcher.Models;
using Microsoft.EntityFrameworkCore;

namespace Dispatcher.Services;

public class ServiceDirectory
{
    private readonly AppDbContext _db;

    public ServiceDirectory(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<Service>> ListAsync()
    {
        return await _db.Services.AsNoTracking().Include(s => s.Owner).OrderBy(s => s.Name).ToListAsync();
    }
}
