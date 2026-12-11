using System.ComponentModel.DataAnnotations;
using Dispatcher.Infrastructure;

namespace Dispatcher.Models;

public class IncidentComment
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Текст комментария обязателен")]
    [StringLength(1000, MinimumLength = 1, ErrorMessage = "От 1 до 1000 символов")]
    public string Content { get; set; } = string.Empty;

    public int IncidentId { get; set; }

    public string AuthorId { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = LocalTime.Now;

    public Incident? Incident { get; set; }
    public AppUser? Author { get; set; }
}
