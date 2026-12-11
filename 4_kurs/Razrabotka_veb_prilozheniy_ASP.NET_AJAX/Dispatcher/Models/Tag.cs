using System.ComponentModel.DataAnnotations;

namespace Dispatcher.Models;

public class Tag
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Название тега обязательно")]
    [StringLength(40, ErrorMessage = "Не длиннее 40 символов")]
    public string Name { get; set; } = string.Empty;

    public ICollection<IncidentTag> IncidentTags { get; set; } = new List<IncidentTag>();
}
