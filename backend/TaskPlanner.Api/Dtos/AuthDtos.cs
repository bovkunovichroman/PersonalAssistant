using System.ComponentModel.DataAnnotations;

namespace TaskPlanner.Api.Dtos;

public record AuthStatusResponse(bool IsConfigured);

public class PinRequest
{
    [Required]
    [RegularExpression(@"^\d{4,6}$", ErrorMessage = "PIN must be 4 to 6 digits.")]
    public string Pin { get; set; } = string.Empty;
}

public class ChangePinRequest
{
    [Required]
    public string CurrentPin { get; set; } = string.Empty;

    [Required]
    [RegularExpression(@"^\d{4,6}$", ErrorMessage = "PIN must be 4 to 6 digits.")]
    public string NewPin { get; set; } = string.Empty;
}

public record AuthResponse(string Token, DateTime ExpiresAt, SettingsDto Settings);
