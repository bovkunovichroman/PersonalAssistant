using System.ComponentModel.DataAnnotations;

namespace TaskPlanner.Api.Dtos;

public class SetTelegramBotTokenRequest
{
    [Required]
    [MinLength(20)]
    [MaxLength(200)]
    public string BotToken { get; set; } = string.Empty;
}

public record TelegramBotTokenResponse(string BotUsername);

public record TelegramLinkStartResponse(string Code, string BotUsername, DateTime ExpiresAt);

public record TelegramLinkStatusResponse(bool Linked);
