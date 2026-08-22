using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaskPlanner.Api.Data;
using TaskPlanner.Api.Dtos;
using TaskPlanner.Api.Models;

namespace TaskPlanner.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/settings")]
public class SettingsController : ControllerBase
{
    private static readonly HashSet<int> AllowedReminderOffsets = new() { 0, 5, 15, 30 };

    private readonly PlannerDbContext _db;

    public SettingsController(PlannerDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<SettingsDto>> GetSettings(CancellationToken ct)
    {
        var settings = await _db.UserSettings.AsNoTracking().FirstOrDefaultAsync(ct);
        return settings is null ? NotFound() : Ok(settings.ToSettingsDto());
    }

    [HttpPut]
    public async Task<ActionResult<SettingsDto>> UpdateSettings([FromBody] UpdateSettingsRequest request, CancellationToken ct)
    {
        var settings = await _db.UserSettings.FirstOrDefaultAsync(ct);
        if (settings is null)
        {
            return NotFound();
        }

        if (request.Language is not null)
        {
            settings.Language = request.Language;
        }

        if (request.Theme is not null)
        {
            settings.Theme = request.Theme;
        }

        if (request.AutoLockMinutes is not null)
        {
            settings.AutoLockMinutes = request.AutoLockMinutes.Value;
        }

        if (!string.IsNullOrWhiteSpace(request.TimeZoneId))
        {
            if (!TryResolveTimeZone(request.TimeZoneId, out var zoneId))
            {
                return BadRequest(new ProblemDetails { Title = "Unknown time zone." });
            }

            settings.TimeZoneId = zoneId;
        }

        if (request.TelegramNotificationsEnabled is not null)
        {
            settings.TelegramNotificationsEnabled = request.TelegramNotificationsEnabled.Value;
        }

        if (request.TelegramReminderOffsetsMinutes is not null)
        {
            if (request.TelegramReminderOffsetsMinutes.Any(o => !AllowedReminderOffsets.Contains(o)))
            {
                return BadRequest(new ProblemDetails { Title = "Unsupported reminder offset." });
            }

            settings.TelegramReminderOffsetsMinutes = request.TelegramReminderOffsetsMinutes
                .Distinct()
                .OrderByDescending(o => o)
                .ToArray();
        }

        settings.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        return Ok(settings.ToSettingsDto());
    }

    /// <summary>
    /// Only zones this host actually knows are stored, so the bot never has to
    /// second-guess the value when it formats a due date.
    /// </summary>
    private static bool TryResolveTimeZone(string candidate, out string zoneId)
    {
        try
        {
            zoneId = TimeZoneInfo.FindSystemTimeZoneById(candidate.Trim()).Id;
            return true;
        }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            zoneId = string.Empty;
            return false;
        }
    }
}
