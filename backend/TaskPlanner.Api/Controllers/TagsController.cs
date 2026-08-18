using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaskPlanner.Api.Data;
using TaskPlanner.Api.Dtos;
using TaskPlanner.Api.Models;

namespace TaskPlanner.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/tags")]
public class TagsController : ControllerBase
{
    private readonly PlannerDbContext _db;

    public TagsController(PlannerDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<TagDto>>> GetTags(CancellationToken ct)
    {
        var tags = await _db.Tags
            .AsNoTracking()
            .OrderBy(t => t.Name)
            .Select(t => new TagDto(t.Id, t.Name, t.ColorHex))
            .ToListAsync(ct);

        return Ok(tags);
    }

    [HttpPost]
    public async Task<ActionResult<TagDto>> CreateTag([FromBody] SaveTagRequest request, CancellationToken ct)
    {
        var name = request.Name.Trim();

        if (await _db.Tags.AnyAsync(t => t.Name.ToLower() == name.ToLower(), ct))
        {
            return Conflict(new ProblemDetails { Title = "A tag with this name already exists." });
        }

        var tag = new Tag { Name = name, ColorHex = request.ColorHex };
        _db.Tags.Add(tag);
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetTags), new { id = tag.Id }, new TagDto(tag.Id, tag.Name, tag.ColorHex));
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<TagDto>> UpdateTag(Guid id, [FromBody] SaveTagRequest request, CancellationToken ct)
    {
        var tag = await _db.Tags.FirstOrDefaultAsync(t => t.Id == id, ct);
        if (tag is null)
        {
            return NotFound();
        }

        var name = request.Name.Trim();

        if (await _db.Tags.AnyAsync(t => t.Id != id && t.Name.ToLower() == name.ToLower(), ct))
        {
            return Conflict(new ProblemDetails { Title = "A tag with this name already exists." });
        }

        tag.Name = name;
        tag.ColorHex = request.ColorHex;
        await _db.SaveChangesAsync(ct);

        return Ok(new TagDto(tag.Id, tag.Name, tag.ColorHex));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteTag(Guid id, CancellationToken ct)
    {
        var tag = await _db.Tags.FirstOrDefaultAsync(t => t.Id == id, ct);
        if (tag is null)
        {
            return NotFound();
        }

        // TaskTags rows are removed by the cascade configured in PlannerDbContext.
        _db.Tags.Remove(tag);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }
}
