namespace TaskPlanner.Api.Models;

/// <summary>Records that a Telegram reminder for a task's due-date offset has already been sent.</summary>
public class TaskReminder
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid TaskId { get; set; }
    public TaskItem Task { get; set; } = null!;

    public int OffsetMinutes { get; set; }
    public DateTime SentAt { get; set; } = DateTime.UtcNow;
}
