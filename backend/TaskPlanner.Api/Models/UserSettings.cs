namespace TaskPlanner.Api.Models;

/// <summary>
/// Single-row table that stores the master PIN hash and the user preferences.
/// </summary>
public class UserSettings
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string PinHash { get; set; } = string.Empty;
    public string Language { get; set; } = "ru";   // "ru" | "en"
    public string Theme { get; set; } = "dark";    // "dark" | "light"
    public int AutoLockMinutes { get; set; } = 15; // 0 = disabled
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
