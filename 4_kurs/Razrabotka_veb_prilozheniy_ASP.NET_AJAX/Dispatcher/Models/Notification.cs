using System.ComponentModel.DataAnnotations;
using Dispatcher.Infrastructure;

namespace Dispatcher.Models;

public class Notification
{
    public int Id { get; set; }

    public string UserId { get; set; } = string.Empty;

    [Required]
    [StringLength(200)]
    public string Message { get; set; } = string.Empty;

    public int? IncidentId { get; set; }

    public bool IsRead { get; set; }

    public DateTime CreatedAt { get; set; } = LocalTime.Now;

    public AppUser? User { get; set; }
    public Incident? Incident { get; set; }
}
