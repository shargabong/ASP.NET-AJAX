using System.ComponentModel.DataAnnotations;
using Dispatcher.Infrastructure;

namespace Dispatcher.Models;

public class Service
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Название обязательно")]
    [StringLength(100, ErrorMessage = "Не длиннее 100 символов")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Не длиннее 500 символов")]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ответственный обязателен")]
    public string OwnerId { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = LocalTime.Now;

    public AppUser? Owner { get; set; }
    public ICollection<Incident> Incidents { get; set; } = new List<Incident>();
}
