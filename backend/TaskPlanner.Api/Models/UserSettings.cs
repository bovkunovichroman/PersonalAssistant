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

    /// <summary>
    /// IANA zone the bot formats due dates in, e.g. "Europe/Moscow". The web client
    /// sends its own offset per request, but the bot has no browser to ask.
    /// </summary>
    public string TimeZoneId { get; set; } = "UTC";

    /// <summary>Bot token from @BotFather. Null until the user configures one.</summary>
    public string? TelegramBotToken { get; set; }
    public string? TelegramBotUsername { get; set; }

    /// <summary>Chat id the bot can message. Set once the user completes the link flow.</summary>
    public string? TelegramChatId { get; set; }
    public bool TelegramNotificationsEnabled { get; set; }

    /// <summary>Minutes-before-due offsets that trigger a reminder, e.g. {15, 30, 5, 0}.</summary>
    public int[] TelegramReminderOffsetsMinutes { get; set; } = new[] { 15, 30, 5, 0 };

    public string? TelegramLinkCode { get; set; }
    public DateTime? TelegramLinkCodeExpiresAt { get; set; }

    /// <summary>Highest Telegram update_id processed so far, so getUpdates never replays history.</summary>
    public int TelegramLastUpdateId { get; set; }

    /// <summary>
    /// What the bot is waiting for the next plain-text message to be, e.g. "new-title"
    /// or "edit-due". Null when the next message should be treated as a command.
    /// </summary>
    public string? TelegramPendingAction { get; set; }

    /// <summary>Task the pending action applies to, for the edit prompts.</summary>
    public Guid? TelegramPendingTaskId { get; set; }

    /// <summary>Last query typed into the bot, so paging through search results keeps working.</summary>
    public string? TelegramLastSearch { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
