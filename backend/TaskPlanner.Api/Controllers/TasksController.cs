using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaskPlanner.Api.Data;
using TaskPlanner.Api.Dtos;
using TaskPlanner.Api.Models;
using TaskStatus = TaskPlanner.Api.Models.TaskStatus;

namespace TaskPlanner.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/tasks")]
public class TasksController : ControllerBase
{
    private readonly PlannerDbContext _db;

    public TasksController(PlannerDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Fetches tasks. The view parameter accepts all | today | upcoming | pinned | completed.
    /// tzOffsetMinutes is the client offset from UTC in minutes so that today/upcoming
    /// line up with the local calendar day of the user.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<TaskDto>>> GetTasks(
        [FromQuery] string? view,
        [FromQuery] TaskStatus? status,
        [FromQuery] TaskPriority? priority,
        [FromQuery] string? search,
        [FromQuery] Guid? tagId,
        [FromQuery] int tzOffsetMinutes = 0,
        CancellationToken ct = default)
    {
        var query = _db.Tasks
            .AsNoTracking()
            .Include(t => t.TaskTags)
            .ThenInclude(tt => tt.Tag)
            .AsQueryable();

        var offset = TimeSpan.FromMinutes(Math.Clamp(tzOffsetMinutes, -840, 840));
        var localNow = DateTime.UtcNow.Add(offset);
        var todayStartUtc = DateTime.SpecifyKind(localNow.Date.Subtract(offset), DateTimeKind.Utc);
        var todayEndUtc = todayStartUtc.AddDays(1);

        switch ((view ?? "all").ToLowerInvariant())
        {
            case "today":
                // Due today, plus anything already overdue and still open.
                query = query.Where(t => t.Status != TaskStatus.Done
                                         && t.DueDate != null
                                         && t.DueDate < todayEndUtc);
                break;
            case "upcoming":
                query = query.Where(t => t.Status != TaskStatus.Done
                                         && t.DueDate != null
                                         && t.DueDate >= todayEndUtc);
                break;
            case "pinned":
                query = query.Where(t => t.IsPinned);
                break;
            case "completed":
                query = query.Where(t => t.Status == TaskStatus.Done);
                break;
        }

        if (status is not null)
        {
            query = query.Where(t => t.Status == status);
        }

        if (priority is not null)
        {
            query = query.Where(t => t.Priority == priority);
        }

        if (tagId is not null)
        {
            query = query.Where(t => t.TaskTags.Any(tt => tt.TagId == tagId));
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = "%" + search.Trim()
                .Replace("\\", "\\\\")
                .Replace("%", "\\%")
                .Replace("_", "\\_") + "%";

            query = query.Where(t =>
                EF.Functions.ILike(t.Title, pattern, "\\") ||
                (t.Description != null && EF.Functions.ILike(t.Description, pattern, "\\")) ||
                t.TaskTags.Any(tt => EF.Functions.ILike(tt.Tag.Name, pattern, "\\")));
        }

        var tasks = await query
            .OrderByDescending(t => t.IsPinned)
            .ThenBy(t => t.SortOrder)
            .ThenBy(t => t.DueDate)
            .ThenByDescending(t => t.Priority)
            .ThenByDescending(t => t.CreatedAt)
            .ToListAsync(ct);

        return Ok(tasks.Select(ToDto).ToList());
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<TaskDto>> GetTask(Guid id, CancellationToken ct)
    {
        var task = await LoadWithTagsAsync(id, ct);
        return task is null ? NotFound() : Ok(ToDto(task));
    }

    [HttpPost]
    public async Task<ActionResult<TaskDto>> CreateTask([FromBody] SaveTaskRequest request, CancellationToken ct)
    {
        if (!await TagsExistAsync(request.TagIds, ct))
        {
            return BadRequest(new ProblemDetails { Title = "One or more tags do not exist." });
        }

        var now = DateTime.UtcNow;

        // New cards land on top of their column.
        var minOrder = await _db.Tasks
            .Where(t => t.Status == request.Status)
            .Select(t => (double?)t.SortOrder)
            .MinAsync(ct) ?? 0d;

        var task = new TaskItem
        {
            Title = request.Title.Trim(),
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description,
            IsPinned = request.IsPinned,
            Status = request.Status,
            Priority = request.Priority,
            DueDate = Normalize(request.DueDate),
            SortOrder = minOrder - 1d,
            CompletedAt = request.Status == TaskStatus.Done ? now : null,
            CreatedAt = now,
            UpdatedAt = now
        };

        foreach (var tagId in request.TagIds.Distinct())
        {
            task.TaskTags.Add(new TaskTag { TaskId = task.Id, TagId = tagId });
        }

        _db.Tasks.Add(task);
        await _db.SaveChangesAsync(ct);

        var created = await LoadWithTagsAsync(task.Id, ct);
        return CreatedAtAction(nameof(GetTask), new { id = task.Id }, ToDto(created!));
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<TaskDto>> UpdateTask(Guid id, [FromBody] SaveTaskRequest request, CancellationToken ct)
    {
        var task = await _db.Tasks.Include(t => t.TaskTags).FirstOrDefaultAsync(t => t.Id == id, ct);
        if (task is null)
        {
            return NotFound();
        }

        if (!await TagsExistAsync(request.TagIds, ct))
        {
            return BadRequest(new ProblemDetails { Title = "One or more tags do not exist." });
        }

        var wasDone = task.Status == TaskStatus.Done;
        var previousDueDate = task.DueDate;

        task.Title = request.Title.Trim();
        task.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description;
        task.IsPinned = request.IsPinned;
        task.Status = request.Status;
        task.Priority = request.Priority;
        task.DueDate = Normalize(request.DueDate);
        task.UpdatedAt = DateTime.UtcNow;
        task.CompletedAt = ResolveCompletedAt(task.CompletedAt, wasDone, request.Status);

        if (previousDueDate != task.DueDate)
        {
            // The due date moved, so any reminders already sent for the old date no longer apply.
            var staleReminders = await _db.TaskReminders.Where(r => r.TaskId == id).ToListAsync(ct);
            _db.TaskReminders.RemoveRange(staleReminders);
        }

        var wanted = request.TagIds.Distinct().ToHashSet();
        var current = task.TaskTags.Select(tt => tt.TagId).ToHashSet();

        foreach (var link in task.TaskTags.Where(tt => !wanted.Contains(tt.TagId)).ToList())
        {
            task.TaskTags.Remove(link);
        }

        foreach (var tagId in wanted.Where(w => !current.Contains(w)))
        {
            task.TaskTags.Add(new TaskTag { TaskId = task.Id, TagId = tagId });
        }

        await _db.SaveChangesAsync(ct);

        var updated = await LoadWithTagsAsync(id, ct);
        return Ok(ToDto(updated!));
    }

    /// <summary>Quick column move used by Kanban drag-and-drop.</summary>
    [HttpPatch("{id:guid}/status")]
    public async Task<ActionResult<TaskDto>> UpdateStatus(Guid id, [FromBody] UpdateStatusRequest request, CancellationToken ct)
    {
        var task = await _db.Tasks.FirstOrDefaultAsync(t => t.Id == id, ct);
        if (task is null)
        {
            return NotFound();
        }

        var wasDone = task.Status == TaskStatus.Done;
        task.Status = request.Status;
        task.UpdatedAt = DateTime.UtcNow;
        task.CompletedAt = ResolveCompletedAt(task.CompletedAt, wasDone, request.Status);

        if (request.SortOrder is not null)
        {
            task.SortOrder = request.SortOrder.Value;
        }
        else
        {
            var maxOrder = await _db.Tasks
                .Where(t => t.Status == request.Status && t.Id != id)
                .Select(t => (double?)t.SortOrder)
                .MaxAsync(ct) ?? 0d;
            task.SortOrder = maxOrder + 1d;
        }

        await _db.SaveChangesAsync(ct);

        var updated = await LoadWithTagsAsync(id, ct);
        return Ok(ToDto(updated!));
    }

    [HttpPatch("{id:guid}/pin")]
    public async Task<ActionResult<TaskDto>> TogglePin(Guid id, CancellationToken ct)
    {
        var task = await _db.Tasks.FirstOrDefaultAsync(t => t.Id == id, ct);
        if (task is null)
        {
            return NotFound();
        }

        task.IsPinned = !task.IsPinned;
        task.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        var updated = await LoadWithTagsAsync(id, ct);
        return Ok(ToDto(updated!));
    }

    [HttpPost("{id:guid}/duplicate")]
    public async Task<ActionResult<TaskDto>> Duplicate(Guid id, CancellationToken ct)
    {
        var source = await _db.Tasks
            .AsNoTracking()
            .Include(t => t.TaskTags)
            .FirstOrDefaultAsync(t => t.Id == id, ct);

        if (source is null)
        {
            return NotFound();
        }

        var now = DateTime.UtcNow;
        var copy = new TaskItem
        {
            Title = source.Title,
            Description = source.Description,
            IsPinned = source.IsPinned,
            Status = TaskStatus.Todo,
            Priority = source.Priority,
            DueDate = source.DueDate,
            SortOrder = source.SortOrder - 0.5d,
            CreatedAt = now,
            UpdatedAt = now
        };

        foreach (var link in source.TaskTags)
        {
            copy.TaskTags.Add(new TaskTag { TaskId = copy.Id, TagId = link.TagId });
        }

        _db.Tasks.Add(copy);
        await _db.SaveChangesAsync(ct);

        var created = await LoadWithTagsAsync(copy.Id, ct);
        return CreatedAtAction(nameof(GetTask), new { id = copy.Id }, ToDto(created!));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteTask(Guid id, CancellationToken ct)
    {
        var task = await _db.Tasks.FirstOrDefaultAsync(t => t.Id == id, ct);
        if (task is null)
        {
            return NotFound();
        }

        _db.Tasks.Remove(task);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    private Task<TaskItem?> LoadWithTagsAsync(Guid id, CancellationToken ct) =>
        _db.Tasks
            .AsNoTracking()
            .Include(t => t.TaskTags)
            .ThenInclude(tt => tt.Tag)
            .FirstOrDefaultAsync(t => t.Id == id, ct);

    private async Task<bool> TagsExistAsync(List<Guid> tagIds, CancellationToken ct)
    {
        var ids = tagIds.Distinct().ToList();
        if (ids.Count == 0)
        {
            return true;
        }

        var found = await _db.Tags.CountAsync(t => ids.Contains(t.Id), ct);
        return found == ids.Count;
    }

    private static DateTime? ResolveCompletedAt(DateTime? current, bool wasDone, TaskStatus newStatus)
    {
        if (newStatus != TaskStatus.Done)
        {
            return null;
        }

        return wasDone ? current : DateTime.UtcNow;
    }

    private static DateTime? Normalize(DateTime? value) =>
        value is null ? null : DateTime.SpecifyKind(value.Value.ToUniversalTime(), DateTimeKind.Utc);

    private static TaskDto ToDto(TaskItem task) => new(
        task.Id,
        task.Title,
        task.Description,
        task.IsPinned,
        task.Status,
        task.Priority,
        task.DueDate,
        task.SortOrder,
        task.CompletedAt,
        task.CreatedAt,
        task.UpdatedAt,
        task.TaskTags
            .Where(tt => tt.Tag is not null)
            .Select(tt => new TagDto(tt.Tag.Id, tt.Tag.Name, tt.Tag.ColorHex))
            .OrderBy(t => t.Name)
            .ToList());
}
