using Dispatcher.Infrastructure;
using Microsoft.AspNetCore.Identity;

namespace Dispatcher.Models;

public class AppUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;

    public string? AvatarUrl { get; set; }

    public DateTime CreatedAt { get; set; } = LocalTime.Now;

    public ICollection<Incident> CreatedIncidents { get; set; } = new List<Incident>();
    public ICollection<IncidentComment> Comments { get; set; } = new List<IncidentComment>();
    public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
}
