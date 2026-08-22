using System.ComponentModel.DataAnnotations;
using TaskPlanner.Api.Models;

namespace TaskPlanner.Api.Dtos;

public record SettingsDto(
    string Language,
    string Theme,
    int AutoLockMinutes,
    string TimeZoneId,
    bool TelegramNotificationsEnabled,
    int[] TelegramReminderOffsetsMinutes,
    bool TelegramBotConfigured,
    string? TelegramBotUsername,
    bool TelegramChatLinked);

public static class SettingsDtoExtensions
{
    public static SettingsDto ToSettingsDto(this UserSettings settings) => new(
        settings.Language,
        settings.Theme,
        settings.AutoLockMinutes,
        settings.TimeZoneId,
        settings.TelegramNotificationsEnabled,
        settings.TelegramReminderOffsetsMinutes,
        !string.IsNullOrEmpty(settings.TelegramBotToken),
        settings.TelegramBotUsername,
        !string.IsNullOrEmpty(settings.TelegramChatId));
}

public class UpdateSettingsRequest
{
    [RegularExpression("^(ru|en)$")]
    public string? Language { get; set; }

    [RegularExpression("^(dark|light)$")]
    public string? Theme { get; set; }

    [Range(0, 240)]
    public int? AutoLockMinutes { get; set; }

    /// <summary>IANA zone id the bot formats due dates in, e.g. "Europe/Moscow".</summary>
    [StringLength(64)]
    public string? TimeZoneId { get; set; }

    public bool? TelegramNotificationsEnabled { get; set; }

    public int[]? TelegramReminderOffsetsMinutes { get; set; }
}
