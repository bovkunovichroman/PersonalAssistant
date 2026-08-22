namespace TaskPlanner.Api.Services.Telegram;

/// <summary>
/// Thin wrapper around the Telegram Bot API (https://core.telegram.org/bots/api).
/// Never throws for API-level failures (bad token, blocked chat, network hiccup) -
/// callers get null/false or an empty list instead.
/// </summary>
public interface ITelegramClient
{
    Task<TelegramBotInfo> GetMeAsync(string botToken, CancellationToken ct);

    /// <summary>Posts a message and returns its message id, or null when Telegram rejected it.</summary>
    Task<int?> SendMessageAsync(string botToken, string chatId, string text, InlineKeyboard? keyboard, CancellationToken ct);

    /// <summary>Rewrites a message the bot posted earlier, so the menu stays a single chat bubble.</summary>
    Task<bool> EditMessageAsync(string botToken, string chatId, int messageId, string text, InlineKeyboard? keyboard, CancellationToken ct);

    /// <summary>Clears the spinner on a tapped inline button, optionally showing a toast.</summary>
    Task AnswerCallbackAsync(string botToken, string callbackId, string? text, bool alert, CancellationToken ct);

    /// <summary>Fills the "/" command list Telegram shows in the compose box.</summary>
    Task SetMyCommandsAsync(string botToken, IReadOnlyList<TelegramBotCommand> commands, CancellationToken ct);

    /// <summary>
    /// Long-polls for updates: the call parks on Telegram's side for up to
    /// <paramref name="timeoutSeconds"/> until something arrives, so the bot reacts
    /// to a button tap immediately instead of on the next scan.
    /// </summary>
    Task<IReadOnlyList<TelegramUpdate>> GetUpdatesAsync(string botToken, int sinceUpdateId, int timeoutSeconds, CancellationToken ct);
}
