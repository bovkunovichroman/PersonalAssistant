using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaskPlanner.Api.Data;
using TaskPlanner.Api.Dtos;
using TaskPlanner.Api.Models;
using TaskPlanner.Api.Services;

namespace TaskPlanner.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly PlannerDbContext _db;
    private readonly ITokenService _tokens;
    private readonly ILoginThrottle _throttle;

    public AuthController(PlannerDbContext db, ITokenService tokens, ILoginThrottle throttle)
    {
        _db = db;
        _tokens = tokens;
        _throttle = throttle;
    }

    private string ClientKey => HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    /// <summary>Tells the client whether a master PIN has already been configured.</summary>
    [HttpGet("status")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthStatusResponse>> GetStatus(CancellationToken ct)
    {
        var configured = await _db.UserSettings.AnyAsync(ct);
        return Ok(new AuthStatusResponse(configured));
    }

    /// <summary>First-run setup: stores the master PIN hash and signs the user in.</summary>
    [HttpPost("setup")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> Setup([FromBody] PinRequest request, CancellationToken ct)
    {
        if (await _db.UserSettings.AnyAsync(ct))
        {
            return Conflict(new ProblemDetails { Title = "PIN is already configured." });
        }

        var settings = new UserSettings
        {
            PinHash = BCrypt.Net.BCrypt.HashPassword(request.Pin)
        };

        _db.UserSettings.Add(settings);
        await _db.SaveChangesAsync(ct);

        _throttle.Reset(ClientKey);
        return Ok(BuildAuthResponse(settings));
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> Login([FromBody] PinRequest request, CancellationToken ct)
    {
        if (_throttle.IsLocked(ClientKey, out var retryAfter))
        {
            Response.Headers.RetryAfter = ((int)retryAfter.TotalSeconds).ToString();
            return StatusCode(StatusCodes.Status429TooManyRequests, new ProblemDetails
            {
                Title = "Too many failed attempts.",
                Detail = $"Try again in {(int)retryAfter.TotalSeconds} seconds."
            });
        }

        var settings = await _db.UserSettings.FirstOrDefaultAsync(ct);
        if (settings is null)
        {
            return NotFound(new ProblemDetails { Title = "PIN is not configured yet." });
        }

        if (!BCrypt.Net.BCrypt.Verify(request.Pin, settings.PinHash))
        {
            _throttle.RegisterFailure(ClientKey);
            return Unauthorized(new ProblemDetails { Title = "Invalid PIN." });
        }

        _throttle.Reset(ClientKey);
        return Ok(BuildAuthResponse(settings));
    }

    [HttpPost("change-pin")]
    [Authorize]
    public async Task<ActionResult<AuthResponse>> ChangePin([FromBody] ChangePinRequest request, CancellationToken ct)
    {
        var settings = await _db.UserSettings.FirstOrDefaultAsync(ct);
        if (settings is null)
        {
            return NotFound(new ProblemDetails { Title = "PIN is not configured yet." });
        }

        if (!BCrypt.Net.BCrypt.Verify(request.CurrentPin, settings.PinHash))
        {
            _throttle.RegisterFailure(ClientKey);
            return Unauthorized(new ProblemDetails { Title = "Invalid PIN." });
        }

        settings.PinHash = BCrypt.Net.BCrypt.HashPassword(request.NewPin);
        settings.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        return Ok(BuildAuthResponse(settings));
    }

    private AuthResponse BuildAuthResponse(UserSettings settings)
    {
        var (token, expiresAt) = _tokens.CreateToken(settings.Id);
        return new AuthResponse(token, expiresAt,
            new SettingsDto(settings.Language, settings.Theme, settings.AutoLockMinutes));
    }
}
