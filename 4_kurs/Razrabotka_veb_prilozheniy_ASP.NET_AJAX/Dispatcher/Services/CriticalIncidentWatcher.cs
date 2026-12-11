using Dispatcher.Data;
using Dispatcher.Hubs;
using Dispatcher.Infrastructure;
using Dispatcher.Models;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace Dispatcher.Services;

// Раз в минуту напоминаем о критичных инцидентах, которые лежат без движения
public class CriticalIncidentWatcher : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan StaleAfter = TimeSpan.FromMinutes(10);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<CriticalIncidentWatcher> _logger;

    public CriticalIncidentWatcher(IServiceScopeFactory scopeFactory, ILogger<CriticalIncidentWatcher> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await TickAsync(stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Фоновая проверка критичных инцидентов упала");
            }

            await Task.Delay(Interval, stoppingToken);
        }
    }

    private async Task TickAsync(CancellationToken stoppingToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var hub = scope.ServiceProvider.GetRequiredService<IHubContext<IncidentHub>>();

        var since = LocalTime.Now - StaleAfter;
        var staleIds = await db.Incidents
            .Where(i => i.Priority == IncidentPriority.Critical
                && i.Status == IncidentStatus.Open
                && i.CreatedAt < since)
            .Select(i => i.Id)
            .ToListAsync(stoppingToken);

        if (staleIds.Count == 0)
        {
            return;
        }

        await hub.Clients.Group(IncidentHub.LobbyGroup).SendAsync(
            "CriticalReminder",
            new { count = staleIds.Count, ids = staleIds },
            stoppingToken);
    }
}
