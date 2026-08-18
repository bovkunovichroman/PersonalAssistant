namespace TaskPlanner.Api.Models;

public class Tag
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string ColorHex { get; set; } = "#5288c1";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<TaskTag> TaskTags { get; set; } = new List<TaskTag>();
}
