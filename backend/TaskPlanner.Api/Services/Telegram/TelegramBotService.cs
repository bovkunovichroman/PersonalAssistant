using Microsoft.EntityFrameworkCore;
using TaskPlanner.Api.Data;

namespace TaskPlanner.Api.Services.Telegram;

/// <summary>
/// Keeps a long poll open against getUpdates so a button tap is handled within
/// milliseconds instead of on the next scan, and hands each update to a scoped
/// <see cref="TelegramUpdateHandler"/>.
/// </summary>
public class TelegramBotService : BackgroundService
{
    /// <summary>How long Telegram parks the request when there is nothing to report.</summary>
    private const int LongPollSeconds = 25;

    private static readonly TimeSpan IdleDelay = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan ErrorBackoff = TimeSpan.FromSeconds(5);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ITelegramClient _client;
    private readonly ILogger<TelegramBotService> _logger;

    /// <summary>Token the "/" command list was last published for, so it is refreshed only on change.</summary>
    private string? _commandsPublishedFor;

    public TelegramBotService(
        IServiceScopeFactory scopeFactory, ITelegramClient client, ILogger<TelegramBotService> logger)
    {
        _scopeFactory = scopeFactory;
        _client = client;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await PollOnceAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Telegram poll failed.");
                await Task.Delay(ErrorBackoff, stoppingToken);
            }
        }
    }

    private async Task PollOnceAsync(CancellationToken ct)
    {
        var (token, language, offset) = await ReadPollStateAsync(ct);

        if (token is null)
        {
            // No bot configured yet - check back occasionally rather than hammering.
            await Task.Delay(IdleDelay, ct);
            return;
        }

        if (_commandsPublishedFor != token)
        {
            await _client.SetMyCommandsAsync(token, TelegramUpdateHandler.BotCommands(TelegramTexts.For(language)), ct);
            _commandsPublishedFor = token;
        }

        var updates = await _client.GetUpdatesAsync(token, offset + 1, LongPollSeconds, ct);

        foreach (var update in updates)
        {
            using var scope = _scopeFactory.CreateScope();
            var handler = scope.ServiceProvider.GetRequiredService<TelegramUpdateHandler>();

            try
            {
                await handler.HandleAsync(update, ct);
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                // The handler still advanced the offset, so a broken update is skipped
                // rather than blocking every later one.
                _logger.LogError(ex, "Telegram update {UpdateId} failed.", update.UpdateId);
            }
        }
    }

    private async Task<(string? Token, string Language, int Offset)> ReadPollStateAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PlannerDbContext>();

        var settings = await db.UserSettings
            .AsNoTracking()
            .Select(s => new { s.TelegramBotToken, s.Language, s.TelegramLastUpdateId })
            .FirstOrDefaultAsync(ct);

        return string.IsNullOrWhiteSpace(settings?.TelegramBotToken)
            ? (null, "ru", 0)
            : (settings.TelegramBotToken, settings.Language, settings.TelegramLastUpdateId);
    }
}
