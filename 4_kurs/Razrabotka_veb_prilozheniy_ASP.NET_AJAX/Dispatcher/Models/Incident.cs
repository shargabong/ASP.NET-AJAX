using System.ComponentModel.DataAnnotations;
using Dispatcher.Infrastructure;

namespace Dispatcher.Models;

public enum IncidentStatus
{
    [Display(Name = "Открыт")]
    Open = 0,
    [Display(Name = "В работе")]
    InProgress = 1,
    [Display(Name = "Решён")]
    Resolved = 2,
    [Display(Name = "Закрыт")]
    Closed = 3
}

public enum IncidentPriority
{
    [Display(Name = "Низкий")]
    Low = 0,
    [Display(Name = "Средний")]
    Medium = 1,
    [Display(Name = "Высокий")]
    High = 2,
    [Display(Name = "Критичный")]
    Critical = 3
}

public static class IncidentLabels
{
    public static string Status(IncidentStatus status) => status switch
    {
        IncidentStatus.Open => "Открыт",
        IncidentStatus.InProgress => "В работе",
        IncidentStatus.Resolved => "Решён",
        IncidentStatus.Closed => "Закрыт",
        _ => status.ToString()
    };

    public static string Priority(IncidentPriority priority) => priority switch
    {
        IncidentPriority.Low => "Низкий",
        IncidentPriority.Medium => "Средний",
        IncidentPriority.High => "Высокий",
        IncidentPriority.Critical => "Критичный",
        _ => priority.ToString()
    };
}

public class Incident
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Заголовок обязателен")]
    [StringLength(150, MinimumLength = 3, ErrorMessage = "От 3 до 150 символов")]
    public string Title { get; set; } = string.Empty;

    [StringLength(2000, ErrorMessage = "Не длиннее 2000 символов")]
    public string Description { get; set; } = string.Empty;

    public IncidentStatus Status { get; set; } = IncidentStatus.Open;

    public IncidentPriority Priority { get; set; } = IncidentPriority.Medium;

    [Required(ErrorMessage = "Нужно выбрать сервис")]
    public int ServiceId { get; set; }

    public string CreatedById { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = LocalTime.Now;

    public DateTime? ResolvedAt { get; set; }

    public Service? Service { get; set; }
    public AppUser? CreatedBy { get; set; }
    public ICollection<IncidentComment> Comments { get; set; } = new List<IncidentComment>();
    public ICollection<IncidentTag> IncidentTags { get; set; } = new List<IncidentTag>();
}
