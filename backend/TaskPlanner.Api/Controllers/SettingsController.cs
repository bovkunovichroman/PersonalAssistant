using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaskPlanner.Api.Data;
using TaskPlanner.Api.Dtos;

namespace TaskPlanner.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/settings")]
public class SettingsController : ControllerBase
{
    private readonly PlannerDbContext _db;

    public SettingsController(PlannerDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<SettingsDto>> GetSettings(CancellationToken ct)
    {
        var settings = await _db.UserSettings.AsNoTracking().FirstOrDefaultAsync(ct);
        return settings is null
            ? NotFound()
            : Ok(new SettingsDto(settings.Language, settings.Theme, settings.AutoLockMinutes));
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

        settings.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        return Ok(new SettingsDto(settings.Language, settings.Theme, settings.AutoLockMinutes));
    }
}
