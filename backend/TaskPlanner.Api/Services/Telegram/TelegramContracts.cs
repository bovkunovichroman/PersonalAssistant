namespace TaskPlanner.Api.Services.Telegram;

public record TelegramBotInfo(bool Ok, string? Username, string? Error);

/// <summary>A plain text message the user sent to the bot.</summary>
public record TelegramIncomingMessage(string ChatId, int MessageId, string? Text);

/// <summary>A tap on one of the inline buttons under a message the bot posted.</summary>
public record TelegramCallbackQuery(string Id, string ChatId, int MessageId, string Data);

/// <summary>Exactly one of <see cref="Message"/> and <see cref="Callback"/> is set.</summary>
public record TelegramUpdate(int UpdateId, TelegramIncomingMessage? Message, TelegramCallbackQuery? Callback);

/// <summary>
/// One inline button. <paramref name="CallbackData"/> is capped by Telegram at 64 bytes,
/// which is why <see cref="TelegramCallbacks"/> writes task ids without dashes.
/// </summary>
public record InlineButton(string Text, string CallbackData);

/// <summary>Rows of inline buttons rendered under a message.</summary>
public sealed class InlineKeyboard
{
    public List<List<InlineButton>> Rows { get; } = new();

    public InlineKeyboard Row(params InlineButton[] buttons)
    {
        if (buttons.Length > 0)
        {
            Rows.Add(buttons.ToList());
        }

        return this;
    }

    /// <summary>Lays buttons out left to right, wrapping onto a new row every <paramref name="perRow"/>.</summary>
    public InlineKeyboard Grid(IEnumerable<InlineButton> buttons, int perRow)
    {
        var row = new List<InlineButton>();

        foreach (var button in buttons)
        {
            row.Add(button);
            if (row.Count == perRow)
            {
                Rows.Add(row);
                row = new List<InlineButton>();
            }
        }

        if (row.Count > 0)
        {
            Rows.Add(row);
        }

        return this;
    }
}

public record TelegramBotCommand(string Command, string Description);
