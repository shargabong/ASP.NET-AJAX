using Dispatcher.Data;
using Dispatcher.Infrastructure;
using Dispatcher.Hubs;
using Dispatcher.Models;
using Microsoft.AspNetCore.SignalR;

namespace Dispatcher.Services;

// События шлём через IHubContext: работают из страниц, API и фоновых задач
public class IncidentEventsService
{
    private readonly IHubContext<IncidentHub> _hub;

    public IncidentEventsService(IHubContext<IncidentHub> hub)
    {
        _hub = hub;
    }

    public async Task IncidentCreatedAsync(Incident incident)
    {
        var payload = new
        {
            id = incident.Id,
            title = incident.Title,
            serviceId = incident.ServiceId,
            serviceName = incident.Service?.Name,
            priority = incident.Priority.ToString(),
            priorityText = IncidentLabels.Priority(incident.Priority),
            priorityCss = IncidentEventsMapping.PriorityCss(incident.Priority),
            status = incident.Status.ToString(),
            statusText = IncidentLabels.Status(incident.Status),
            statusCss = IncidentEventsMapping.StatusCss(incident.Status),
            createdAt = LocalTime.ToLocalString(incident.CreatedAt, "dd.MM HH:mm")
        };

        await _hub.Clients.Groups(IncidentHub.ServiceGroup(incident.ServiceId), IncidentHub.LobbyGroup)
            .SendAsync("IncidentCreated", payload);

        await _hub.Clients.Group(IncidentHub.LobbyGroup)
            .SendAsync("DashboardDirty", new { reason = "IncidentCreated", incidentId = incident.Id });
    }

    public async Task StatusChangedAsync(Incident incident, IncidentStatus newStatus)
    {
        var payload = new
        {
            id = incident.Id,
            status = newStatus.ToString(),
            statusText = IncidentLabels.Status(newStatus),
            statusCss = IncidentEventsMapping.StatusCss(newStatus),
            serviceId = incident.ServiceId
        };

        await _hub.Clients.Groups(IncidentHub.ServiceGroup(incident.ServiceId), IncidentHub.LobbyGroup)
            .SendAsync("StatusChanged", payload);
    }

    public async Task CommentAddedAsync(Incident incident, int commentId, string author, string content)
    {
        var payload = new
        {
            incidentId = incident.Id,
            commentId,
            author,
            content,
            createdAt = LocalTime.ToLocalString(LocalTime.Now, "dd.MM HH:mm")
        };

        await _hub.Clients.Group(IncidentHub.ServiceGroup(incident.ServiceId))
            .SendAsync("CommentAdded", payload);
    }
}

public static class IncidentEventsMapping
{
    public static string StatusCss(IncidentStatus status) => status switch
    {
        IncidentStatus.Open => "badge-status-open",
        IncidentStatus.InProgress => "badge-status-progress",
        IncidentStatus.Resolved => "badge-status-resolved",
        _ => "badge-status-closed"
    };

    public static string PriorityCss(IncidentPriority priority) => priority switch
    {
        IncidentPriority.Low => "badge-priority-low",
        IncidentPriority.Medium => "badge-priority-medium",
        IncidentPriority.High => "badge-priority-high",
        _ => "badge-priority-critical"
    };
}
