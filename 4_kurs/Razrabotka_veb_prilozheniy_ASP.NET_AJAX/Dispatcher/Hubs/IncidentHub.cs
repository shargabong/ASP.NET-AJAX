using System.Security.Claims;
using Dispatcher.Authorization;
using Dispatcher.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace Dispatcher.Hubs;

[Authorize(AuthenticationSchemes = "Identity.Application,Bearer")]
// Группы: lobby (дашборд) и service:{id} (карточка инцидента)
public class IncidentHub : Hub
{
    public const string LobbyGroup = "lobby";

    private readonly ILogger<IncidentHub> _logger;
    private readonly AppDbContext _db;

    public IncidentHub(ILogger<IncidentHub> logger, AppDbContext db)
    {
        _logger = logger;
        _db = db;
    }

    public static string ServiceGroup(int serviceId) => $"service:{serviceId}";

    public override async Task OnConnectedAsync()
    {
        var displayName = await GetDisplayNameAsync();
        await Groups.AddToGroupAsync(Context.ConnectionId, LobbyGroup);

        await Clients.OthersInGroup(LobbyGroup)
            .SendAsync("UserOnline", new { user = displayName });

        _logger.LogInformation("SignalR: подключился {User} ({Conn})", displayName, Context.ConnectionId);
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var displayName = await GetDisplayNameAsync();

        await Clients.OthersInGroup(LobbyGroup)
            .SendAsync("UserOffline", new { user = displayName });

        _logger.LogInformation("SignalR: отключился {User} ({Conn})", displayName, Context.ConnectionId);
        await base.OnDisconnectedAsync(exception);
    }

    public async Task JoinServiceGroup(int serviceId)
    {
        if (!await CanAccessServiceAsync(serviceId))
        {
            return;
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, ServiceGroup(serviceId));
    }

    public async Task LeaveServiceGroup(int serviceId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, ServiceGroup(serviceId));
    }

    private async Task<bool> CanAccessServiceAsync(int serviceId)
    {
        if (Context.User!.IsInRole(AppRoles.Admin))
        {
            return true;
        }

        var userId = GetUserId();
        return await _db.Services.AnyAsync(s => s.Id == serviceId
            && (s.OwnerId == userId || s.Incidents.Any(i => i.CreatedById == userId)));
    }

    private async Task<string> GetDisplayNameAsync()
    {
        var userId = GetUserId();
        if (string.IsNullOrEmpty(userId))
        {
            return "аноним";
        }

        var fullName = await _db.Users
            .Where(u => u.Id == userId)
            .Select(u => u.FullName)
            .FirstOrDefaultAsync();

        return string.IsNullOrWhiteSpace(fullName) ? Context.User!.Identity?.Name ?? "аноним" : fullName;
    }

    private string GetUserId() =>
        Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? string.Empty;
}
