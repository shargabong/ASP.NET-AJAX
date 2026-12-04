using System.ComponentModel.DataAnnotations;

namespace TaskFlowApi.Entities;

public enum TaskStatus { ToDo, InProgress, Done }

public class TaskItem
{
    public int Id { get; set; }
    public int ProjectId { get; set; }

    [Required(ErrorMessage = "The Title field is required.")]
    [MinLength(5)]
    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;
    public TaskStatus? Status { get; set; }
    public int AssignedToId { get; set; }

    [FutureDate(ErrorMessage = "Due date must be in the future.")]
    public DateTime? DueDate { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class FutureDateAttribute : ValidationAttribute
{
    public override bool IsValid(object? value)
    {
        if (value is null) return true;
        if (value is DateTime dateTime) return dateTime > DateTime.UtcNow;
        return false;
    }
}