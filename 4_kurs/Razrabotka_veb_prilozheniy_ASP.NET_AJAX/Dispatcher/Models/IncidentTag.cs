namespace Dispatcher.Models;

public class IncidentTag
{
    public int IncidentId { get; set; }
    public int TagId { get; set; }

    public Incident? Incident { get; set; }
    public Tag? Tag { get; set; }
}
