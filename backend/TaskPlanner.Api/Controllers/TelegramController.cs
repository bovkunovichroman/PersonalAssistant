using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaskPlanner.Api.Data;
using TaskPlanner.Api.Dtos;
using TaskPlanner.Api.Services.Telegram;

namespace TaskPlanner.Api.Controllers;

/// <summary>
/// Bot-token configuration and the chat-link handshake. The reminder background
/// service (<see cref="TelegramReminderService"/>) owns polling for the link code
/// and actually sending reminders; this controller only manages the settings state
/// the user drives from the Settings sheet.
/// </summary>
[ApiController]
[Authorize]
[Route("api/settings/telegram")]
public class TelegramController : ControllerBase
{
    private readonly PlannerDbContext _db;
    private readonly ITelegramClient _telegram;

    public TelegramController(PlannerDbContext db, ITelegramClient telegram)
    {
        _db = db;
        _telegram = telegram;
    }

    [HttpPost("bot-token")]
    public async Task<ActionResult<TelegramBotTokenResponse>> SetBotToken(
        [FromBody] SetTelegramBotTokenRequest request, CancellationToken ct)
    {
        var settings = await _db.UserSettings.FirstOrDefaultAsync(ct);
        if (settings is null)
        {
            return NotFound();
        }

        var token = request.BotToken.Trim();
        var info = await _telegram.GetMeAsync(token, ct);
        if (!info.Ok || string.IsNullOrEmpty(info.Username))
        {
            return BadRequest(new ProblemDetails { Title = info.Error ?? "Telegram rejected this bot token." });
        }

        // A new bot invalidates any previous chat link, pending code and update cursor.
        settings.TelegramBotToken = token;
        settings.TelegramBotUsername = info.Username;
        settings.TelegramChatId = null;
        settings.TelegramLinkCode = null;
        settings.TelegramLinkCodeExpiresAt = null;
        settings.TelegramLastUpdateId = 0;
        settings.TelegramPendingAction = null;
        settings.TelegramPendingTaskId = null;
        settings.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);

        // Fills the "/" list in the compose box before the user ever opens the chat.
        await _telegram.SetMyCommandsAsync(
            token, TelegramUpdateHandler.BotCommands(TelegramTexts.For(settings.Language)), ct);

        return Ok(new TelegramBotTokenResponse(info.Username));
    }

    [HttpPost("link/start")]
    public async Task<ActionResult<TelegramLinkStartResponse>> StartLink(CancellationToken ct)
    {
        var settings = await _db.UserSettings.FirstOrDefaultAsync(ct);
        if (settings is null)
        {
            return NotFound();
        }

        if (string.IsNullOrEmpty(settings.TelegramBotToken) || string.IsNullOrEmpty(settings.TelegramBotUsername))
        {
            return BadRequest(new ProblemDetails { Title = "Configure a bot token first." });
        }

        var code = Random.Shared.Next(100000, 1000000).ToString();
        var expiresAt = DateTime.UtcNow.AddMinutes(10);

        settings.TelegramLinkCode = code;
        settings.TelegramLinkCodeExpiresAt = expiresAt;
        settings.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        return Ok(new TelegramLinkStartResponse(code, settings.TelegramBotUsername, expiresAt));
    }

    [HttpGet("link/status")]
    public async Task<ActionResult<TelegramLinkStatusResponse>> LinkStatus(CancellationToken ct)
    {
        var settings = await _db.UserSettings.AsNoTracking().FirstOrDefaultAsync(ct);
        if (settings is null)
        {
            return NotFound();
        }

        return Ok(new TelegramLinkStatusResponse(!string.IsNullOrEmpty(settings.TelegramChatId)));
    }

    [HttpPost("unlink")]
    public async Task<IActionResult> Unlink(CancellationToken ct)
    {
        var settings = await _db.UserSettings.FirstOrDefaultAsync(ct);
        if (settings is null)
        {
            return NotFound();
        }

        settings.TelegramChatId = null;
        settings.TelegramLinkCode = null;
        settings.TelegramLinkCodeExpiresAt = null;
        settings.TelegramPendingAction = null;
        settings.TelegramPendingTaskId = null;
        settings.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        return NoContent();
    }

    [HttpPost("test")]
    public async Task<IActionResult> SendTest(CancellationToken ct)
    {
        var settings = await _db.UserSettings.AsNoTracking().FirstOrDefaultAsync(ct);
        if (settings is null)
        {
            return NotFound();
        }

        if (string.IsNullOrEmpty(settings.TelegramBotToken) || string.IsNullOrEmpty(settings.TelegramChatId))
        {
            return BadRequest(new ProblemDetails { Title = "Telegram is not connected yet." });
        }

        var text = settings.Language == "en"
            ? "✅ Test message from Task Planner. Notifications are working.\n\nTap /menu to open the bot menu."
            : "✅ Тестовое сообщение от Task Planner. Уведомления работают.\n\nНажмите /menu, чтобы открыть меню бота.";

        var sent = await _telegram.SendMessageAsync(settings.TelegramBotToken, settings.TelegramChatId, text, null, ct);
        return sent is not null
            ? NoContent()
            : StatusCode(StatusCodes.Status502BadGateway, new ProblemDetails { Title = "Telegram did not accept the message." });
    }
}
