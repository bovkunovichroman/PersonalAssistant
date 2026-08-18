using System.ComponentModel.DataAnnotations;
using TaskPlanner.Api.Models;
using TaskStatus = TaskPlanner.Api.Models.TaskStatus;

namespace TaskPlanner.Api.Dtos;

public record TaskDto(
    Guid Id,
    string Title,
    string? Description,
    bool IsPinned,
    TaskStatus Status,
    TaskPriority Priority,
    DateTime? DueDate,
    double SortOrder,
    DateTime? CompletedAt,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    IReadOnlyList<TagDto> Tags);

public class SaveTaskRequest
{
    [Required]
    [StringLength(300, MinimumLength = 1)]
    public string Title { get; set; } = string.Empty;

    [StringLength(20000)]
    public string? Description { get; set; }

    public bool IsPinned { get; set; }

    public TaskStatus Status { get; set; } = TaskStatus.Todo;

    public TaskPriority Priority { get; set; } = TaskPriority.Medium;

    public DateTime? DueDate { get; set; }

    public List<Guid> TagIds { get; set; } = new();
}

public class UpdateStatusRequest
{
    [Required]
    public TaskStatus Status { get; set; }

    /// <summary>Optional Kanban position. When omitted the card is appended to the end of the column.</summary>
    public double? SortOrder { get; set; }
}

public record PinStateResponse(Guid Id, bool IsPinned);
