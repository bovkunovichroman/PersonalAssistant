namespace TaskPlanner.Api.Services;

public class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Key { get; set; } = string.Empty;
    public string Issuer { get; set; } = "TaskPlanner";
    public string Audience { get; set; } = "TaskPlannerApp";
    public int ExpiryDays { get; set; } = 30;
}
