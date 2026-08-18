using System.ComponentModel.DataAnnotations;

namespace TaskPlanner.Api.Dtos;

public record SettingsDto(string Language, string Theme, int AutoLockMinutes);

public class UpdateSettingsRequest
{
    [RegularExpression("^(ru|en)$")]
    public string? Language { get; set; }

    [RegularExpression("^(dark|light)$")]
    public string? Theme { get; set; }

    [Range(0, 240)]
    public int? AutoLockMinutes { get; set; }
}
