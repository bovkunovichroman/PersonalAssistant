using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace TaskPlanner.Api.Services.Telegram;

public class TelegramClient : ITelegramClient
{
    private readonly HttpClient _http;
    private readonly ILogger<TelegramClient> _logger;

    public TelegramClient(HttpClient http, ILogger<TelegramClient> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task<TelegramBotInfo> GetMeAsync(string botToken, CancellationToken ct)
    {
        try
        {
            // Leading slash matters: without it, "bot<token>:.../getMe" parses as an absolute
            // URI with scheme "bot<token>" (the colon before any slash looks like a scheme
            // separator to System.Uri), silently ignoring HttpClient.BaseAddress.
            var response = await _http.GetFromJsonAsync<TelegramEnvelope<TelegramUser>>(
                $"/bot{botToken}/getMe", ct);

            if (response is { Ok: true, Result: not null })
            {
                return new TelegramBotInfo(true, response.Result.Username, null);
            }

            return new TelegramBotInfo(false, null, response?.Description ?? "Telegram rejected the token.");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Telegram getMe failed.");
            return new TelegramBotInfo(false, null, ex.Message);
        }
    }

    public async Task<int?> SendMessageAsync(
        string botToken, string chatId, string text, InlineKeyboard? keyboard, CancellationToken ct)
    {
        var payload = new Dictionary<string, object?>
        {
            ["chat_id"] = chatId,
            ["text"] = text,
            ["parse_mode"] = "HTML",
            ["disable_web_page_preview"] = true,
            ["reply_markup"] = ToReplyMarkup(keyboard)
        };

        var result = await PostAsync<TelegramMessageDto>(botToken, "sendMessage", payload, ct);
        return result?.MessageId;
    }

    public async Task<bool> EditMessageAsync(
        string botToken, string chatId, int messageId, string text, InlineKeyboard? keyboard, CancellationToken ct)
    {
        var payload = new Dictionary<string, object?>
        {
            ["chat_id"] = chatId,
            ["message_id"] = messageId,
            ["text"] = text,
            ["parse_mode"] = "HTML",
            ["disable_web_page_preview"] = true,
            ["reply_markup"] = ToReplyMarkup(keyboard)
        };

        try
        {
            var response = await _http.PostAsJsonAsync($"/bot{botToken}/editMessageText", Compact(payload), ct);
            if (response.IsSuccessStatusCode)
            {
                return true;
            }

            var body = await response.Content.ReadAsStringAsync(ct);

            // Tapping the button that is already open makes Telegram answer 400
            // "message is not modified". The screen is already what the caller wants,
            // so this counts as success - reporting failure would post a duplicate.
            if (body.Contains("message is not modified", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            _logger.LogWarning("Telegram editMessageText failed with {Status}: {Body}", response.StatusCode, body);
            return false;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Telegram editMessageText threw.");
            return false;
        }
    }

    public async Task AnswerCallbackAsync(
        string botToken, string callbackId, string? text, bool alert, CancellationToken ct)
    {
        var payload = new Dictionary<string, object?>
        {
            ["callback_query_id"] = callbackId,
            ["text"] = text,
            ["show_alert"] = alert
        };

        await PostAsync<JsonElement?>(botToken, "answerCallbackQuery", payload, ct);
    }

    public async Task SetMyCommandsAsync(
        string botToken, IReadOnlyList<TelegramBotCommand> commands, CancellationToken ct)
    {
        var payload = new Dictionary<string, object?>
        {
            ["commands"] = commands.Select(c => new { command = c.Command, description = c.Description }).ToList()
        };

        await PostAsync<JsonElement?>(botToken, "setMyCommands", payload, ct);
    }

    public async Task<IReadOnlyList<TelegramUpdate>> GetUpdatesAsync(
        string botToken, int sinceUpdateId, int timeoutSeconds, CancellationToken ct)
    {
        try
        {
            // allowed_updates is a JSON array in the query string: ["message","callback_query"].
            var url = $"/bot{botToken}/getUpdates?offset={sinceUpdateId}&timeout={timeoutSeconds}"
                      + "&allowed_updates=%5B%22message%22%2C%22callback_query%22%5D";

            var response = await _http.GetFromJsonAsync<TelegramEnvelope<List<TelegramUpdateDto>>>(url, ct);

            if (response is not { Ok: true, Result: not null })
            {
                return Array.Empty<TelegramUpdate>();
            }

            return response.Result.Select(Map).ToList();
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Telegram getUpdates failed.");
            return Array.Empty<TelegramUpdate>();
        }
    }

    private static TelegramUpdate Map(TelegramUpdateDto dto)
    {
        if (dto.CallbackQuery is { Message.Chat: not null, Data: not null } callback)
        {
            return new TelegramUpdate(dto.UpdateId, null, new TelegramCallbackQuery(
                callback.Id,
                callback.Message.Chat.Id.ToString(),
                callback.Message.MessageId,
                callback.Data));
        }

        if (dto.Message?.Chat is not null)
        {
            return new TelegramUpdate(dto.UpdateId, new TelegramIncomingMessage(
                dto.Message.Chat.Id.ToString(),
                dto.Message.MessageId,
                dto.Message.Text), null);
        }

        // An update kind we do not handle still has to advance the offset, so it is
        // reported with both payloads null rather than dropped.
        return new TelegramUpdate(dto.UpdateId, null, null);
    }

    private async Task<T?> PostAsync<T>(
        string botToken, string method, Dictionary<string, object?> payload, CancellationToken ct)
    {
        try
        {
            var response = await _http.PostAsJsonAsync($"/bot{botToken}/{method}", Compact(payload), ct);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Telegram {Method} failed with {Status}: {Body}",
                    method, response.StatusCode, await response.Content.ReadAsStringAsync(ct));
                return default;
            }

            var envelope = await response.Content.ReadFromJsonAsync<TelegramEnvelope<T>>(cancellationToken: ct);
            return envelope is { Ok: true } ? envelope.Result : default;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Telegram {Method} threw.", method);
            return default;
        }
    }

    /// <summary>
    /// Drops the unset parameters. Telegram does not treat a JSON null as "absent":
    /// answerCallbackQuery with "text": null pops up a toast reading "null", so an
    /// optional value has to be left out of the payload entirely.
    /// </summary>
    private static Dictionary<string, object> Compact(Dictionary<string, object?> payload) =>
        payload.Where(pair => pair.Value is not null)
               .ToDictionary(pair => pair.Key, pair => pair.Value!);

    private static object? ToReplyMarkup(InlineKeyboard? keyboard)
    {
        if (keyboard is null || keyboard.Rows.Count == 0)
        {
            return null;
        }

        return new
        {
            inline_keyboard = keyboard.Rows
                .Select(row => row.Select(b => new { text = b.Text, callback_data = b.CallbackData }).ToList())
                .ToList()
        };
    }

    private class TelegramEnvelope<T>
    {
        [JsonPropertyName("ok")]
        public bool Ok { get; set; }

        [JsonPropertyName("result")]
        public T? Result { get; set; }

        [JsonPropertyName("description")]
        public string? Description { get; set; }
    }

    private class TelegramUser
    {
        [JsonPropertyName("username")]
        public string? Username { get; set; }
    }

    private class TelegramUpdateDto
    {
        [JsonPropertyName("update_id")]
        public int UpdateId { get; set; }

        [JsonPropertyName("message")]
        public TelegramMessageDto? Message { get; set; }

        [JsonPropertyName("callback_query")]
        public TelegramCallbackQueryDto? CallbackQuery { get; set; }
    }

    private class TelegramCallbackQueryDto
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("data")]
        public string? Data { get; set; }

        [JsonPropertyName("message")]
        public TelegramMessageDto? Message { get; set; }
    }

    private class TelegramMessageDto
    {
        [JsonPropertyName("message_id")]
        public int MessageId { get; set; }

        [JsonPropertyName("text")]
        public string? Text { get; set; }

        [JsonPropertyName("chat")]
        public TelegramChatDto? Chat { get; set; }
    }

    private class TelegramChatDto
    {
        [JsonPropertyName("id")]
        public long Id { get; set; }
    }
}
