using System.ComponentModel.DataAnnotations;

namespace TaskPlanner.Api.Dtos;

public record TagDto(Guid Id, string Name, string ColorHex);

public class SaveTagRequest
{
    [Required]
    [StringLength(60, MinimumLength = 1)]
    public string Name { get; set; } = string.Empty;

    [RegularExpression(@"^#(?:[0-9a-fA-F]{3}|[0-9a-fA-F]{6})$", ErrorMessage = "ColorHex must be a hex color, e.g. #5288c1.")]
    public string ColorHex { get; set; } = "#5288c1";
}
