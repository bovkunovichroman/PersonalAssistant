using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace TaskPlanner.Api.Services;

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

    public async Task<bool> SendMessageAsync(string botToken, string chatId, string text, CancellationToken ct)
    {
        try
        {
            var payload = new { chat_id = chatId, text, parse_mode = "HTML" };
            var response = await _http.PostAsJsonAsync($"/bot{botToken}/sendMessage", payload, ct);
            if (response.IsSuccessStatusCode)
            {
                return true;
            }

            _logger.LogWarning("Telegram sendMessage failed with {Status}.", response.StatusCode);
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Telegram sendMessage threw.");
            return false;
        }
    }

    public async Task<IReadOnlyList<TelegramUpdate>> GetUpdatesAsync(string botToken, int sinceUpdateId, CancellationToken ct)
    {
        try
        {
            var response = await _http.GetFromJsonAsync<TelegramEnvelope<List<TelegramUpdateDto>>>(
                $"/bot{botToken}/getUpdates?offset={sinceUpdateId}&timeout=0", ct);

            if (response is not { Ok: true, Result: not null })
            {
                return Array.Empty<TelegramUpdate>();
            }

            return response.Result
                .Where(u => u.Message?.Chat is not null)
                .Select(u => new TelegramUpdate(u.UpdateId, u.Message!.Chat.Id.ToString(), u.Message.Text))
                .ToList();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Telegram getUpdates failed.");
            return Array.Empty<TelegramUpdate>();
        }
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
    }

    private class TelegramMessageDto
    {
        [JsonPropertyName("text")]
        public string? Text { get; set; }

        [JsonPropertyName("chat")]
        public TelegramChatDto Chat { get; set; } = null!;
    }

    private class TelegramChatDto
    {
        [JsonPropertyName("id")]
        public long Id { get; set; }
    }
}
