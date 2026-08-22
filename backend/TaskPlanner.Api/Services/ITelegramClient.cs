namespace TaskPlanner.Api.Services;

public record TelegramBotInfo(bool Ok, string? Username, string? Error);

public record TelegramUpdate(int UpdateId, string ChatId, string? Text);

/// <summary>
/// Thin wrapper around the Telegram Bot API (https://core.telegram.org/bots/api).
/// Never throws for API-level failures (bad token, blocked chat, network hiccup) -
/// callers get a result object or an empty list instead.
/// </summary>
public interface ITelegramClient
{
    Task<TelegramBotInfo> GetMeAsync(string botToken, CancellationToken ct);

    Task<bool> SendMessageAsync(string botToken, string chatId, string text, CancellationToken ct);

    /// <summary>Long-poll-free fetch (timeout=0): whatever is queued right now, starting after <paramref name="sinceUpdateId"/>.</summary>
    Task<IReadOnlyList<TelegramUpdate>> GetUpdatesAsync(string botToken, int sinceUpdateId, CancellationToken ct);
}
