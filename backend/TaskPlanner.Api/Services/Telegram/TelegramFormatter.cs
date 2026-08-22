using System.Globalization;
using System.Text;
using TaskPlanner.Api.Models;
using TaskStatus = TaskPlanner.Api.Models.TaskStatus;

namespace TaskPlanner.Api.Services.Telegram;

/// <summary>
/// Renders tasks as Telegram HTML. Every value that came from the user is escaped,
/// and long descriptions are trimmed so a card never approaches the 4096-char limit.
/// </summary>
public sealed class TelegramFormatter
{
    private const int DescriptionLimit = 600;
    private const int ButtonTitleLimit = 30;

    private readonly TelegramTexts _texts;
    private readonly TimeZoneInfo _zone;
    private readonly CultureInfo _culture;

    public TelegramFormatter(TelegramTexts texts, TimeZoneInfo zone)
    {
        _texts = texts;
        _zone = zone;
        _culture = ResolveCulture(texts.Culture);
    }

    /// <summary>
    /// Falls back to the invariant culture instead of throwing. A host built in
    /// globalization-invariant mode knows no named culture, and English month names
    /// beat a reminder loop that dies on every tick.
    /// </summary>
    private static CultureInfo ResolveCulture(string name)
    {
        try
        {
            return CultureInfo.GetCultureInfo(name);
        }
        catch (CultureNotFoundException)
        {
            return CultureInfo.InvariantCulture;
        }
    }

    /// <summary>Resolves an IANA id such as "Europe/Moscow", falling back to UTC.</summary>
    public static TimeZoneInfo ResolveZone(string? timeZoneId)
    {
        if (string.IsNullOrWhiteSpace(timeZoneId))
        {
            return TimeZoneInfo.Utc;
        }

        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            return TimeZoneInfo.Utc;
        }
    }

    public static string Escape(string? value) => (value ?? string.Empty)
        .Replace("&", "&amp;")
        .Replace("<", "&lt;")
        .Replace(">", "&gt;");

    public DateTime ToLocal(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(
        DateTime.SpecifyKind(utc, DateTimeKind.Utc), _zone);

    public DateTime ToUtc(DateTime local) => TimeZoneInfo.ConvertTimeToUtc(
        DateTime.SpecifyKind(local, DateTimeKind.Unspecified), _zone);

    /// <summary>"now" in the user's zone, which is what the relative date buttons anchor on.</summary>
    public DateTime LocalNow(DateTime nowUtc) => ToLocal(nowUtc);

    /// <summary>The full task view: title, description, due date, priority, status, tags.</summary>
    public string TaskCard(TaskItem task, DateTime nowUtc, string? header = null)
    {
        var card = new StringBuilder();

        if (!string.IsNullOrEmpty(header))
        {
            card.Append(header).Append("\n\n");
        }

        card.Append(PriorityEmoji(task.Priority))
            .Append(' ')
            .Append("<b>").Append(Escape(task.Title)).Append("</b>");

        if (!string.IsNullOrWhiteSpace(task.Description))
        {
            card.Append("\n\n").Append(Escape(Trim(task.Description!, DescriptionLimit)));
        }

        card.Append("\n\n🗓 ").Append(_texts.Due).Append(": ");
        card.Append(task.DueDate is null ? _texts.NoDue : DueWithHint(task.DueDate.Value, nowUtc));

        card.Append("\n❗️ ").Append(_texts.Priority).Append(": ").Append(_texts.PriorityName(task.Priority));
        card.Append("\n📊 ").Append(_texts.Status).Append(": ")
            .Append(StatusEmoji(task.Status)).Append(' ').Append(_texts.StatusName(task.Status));

        var tags = TagNames(task);
        if (tags.Count > 0)
        {
            card.Append("\n🏷 ").Append(Escape(string.Join(", ", tags)));
        }

        if (task.IsPinned)
        {
            card.Append('\n').Append(_texts.Pinned);
        }

        if (task.Status == TaskStatus.Done && task.CompletedAt is not null)
        {
            card.Append("\n✅ ").Append(_texts.CompletedAt).Append(": ")
                .Append(ToLocal(task.CompletedAt.Value).ToString("d MMM, HH:mm", _culture));
        }

        return card.ToString();
    }

    /// <summary>One entry in a list message - two lines, so the details are visible without opening the task.</summary>
    public string TaskLine(TaskItem task, DateTime nowUtc)
    {
        var line = new StringBuilder();
        line.Append(PriorityEmoji(task.Priority)).Append(' ')
            .Append("<b>").Append(Escape(task.Title)).Append("</b>");

        var details = new List<string>();

        if (task.DueDate is not null)
        {
            details.Add(DueWithHint(task.DueDate.Value, nowUtc));
        }

        details.Add(_texts.PriorityName(task.Priority));

        if (task.Status != TaskStatus.Todo)
        {
            details.Add(_texts.StatusName(task.Status));
        }

        var tags = TagNames(task);
        if (tags.Count > 0)
        {
            details.Add("🏷 " + Escape(string.Join(", ", tags)));
        }

        line.Append("\n<i>").Append(string.Join(" · ", details)).Append("</i>");

        if (!string.IsNullOrWhiteSpace(task.Description))
        {
            line.Append('\n').Append(Escape(Trim(task.Description!.ReplaceLineEndings(" "), 90)));
        }

        return line.ToString();
    }

    /// <summary>Label for the button that opens a task from a list.</summary>
    public string TaskButton(TaskItem task) =>
        $"{PriorityEmoji(task.Priority)} {Trim(task.Title.ReplaceLineEndings(" "), ButtonTitleLimit)}";

    /// <summary>Absolute date plus a relative hint, e.g. "22 авг, пт, 18:00 (через 2 ч)".</summary>
    public string DueWithHint(DateTime dueUtc, DateTime nowUtc)
    {
        var absolute = ToLocal(dueUtc).ToString("d MMM, ddd, HH:mm", _culture);
        var delta = dueUtc - nowUtc;

        var hint = delta < TimeSpan.Zero
            ? string.Format(_culture, _texts.Overdue, _texts.Duration(-delta))
            : string.Format(_culture, _texts.InTime, _texts.Duration(delta));

        return $"{absolute} ({hint})";
    }

    public string ShortDue(DateTime dueUtc) => ToLocal(dueUtc).ToString("d MMM HH:mm", _culture);

    public static string PriorityEmoji(TaskPriority priority) => priority switch
    {
        TaskPriority.Low => "⚪️",
        TaskPriority.Medium => "🔵",
        TaskPriority.High => "🟠",
        _ => "🔴"
    };

    public static string StatusEmoji(TaskStatus status) => status switch
    {
        TaskStatus.Todo => "⭕️",
        TaskStatus.InProgress => "🔄",
        _ => "✅"
    };

    private static List<string> TagNames(TaskItem task) => task.TaskTags
        .Where(tt => tt.Tag is not null)
        .Select(tt => tt.Tag.Name)
        .OrderBy(n => n, StringComparer.CurrentCultureIgnoreCase)
        .ToList();

    private static string Trim(string value, int limit)
    {
        var collapsed = value.Trim();
        return collapsed.Length <= limit ? collapsed : collapsed[..(limit - 1)].TrimEnd() + "…";
    }
}
