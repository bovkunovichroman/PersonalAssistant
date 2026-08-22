using System.Globalization;
using System.Text.RegularExpressions;

namespace TaskPlanner.Api.Services.Telegram;

/// <summary>
/// Reads the free-text due dates people actually type into a chat: "18:00",
/// "25.12 18:30", "завтра 9:00", "+2ч". Everything is interpreted in the user's
/// zone and returned as UTC.
/// </summary>
public static partial class TelegramDateParser
{
    /// <summary>Time assumed when a message names a day but no clock time.</summary>
    private static readonly TimeSpan DefaultTime = new(9, 0, 0);

    public static DateTime? TryParse(string input, TelegramFormatter formatter, DateTime nowUtc)
    {
        var text = input.Trim().ToLowerInvariant();
        if (text.Length == 0)
        {
            return null;
        }

        var localNow = formatter.LocalNow(nowUtc);

        if (TryParseRelative(text, localNow) is { } relative)
        {
            return formatter.ToUtc(relative);
        }

        var (dayOffset, remainder) = StripDayWord(text);

        // The date is matched first and cut out of the string, because "01.01" would
        // otherwise also satisfy the hh.mm time pattern and be read as 01:01.
        var dateMatch = DateRegex().Match(remainder);
        var timeText = dateMatch.Success ? remainder.Remove(dateMatch.Index, dateMatch.Length) : remainder;
        var time = TryParseTime(timeText);

        if (dayOffset is not null)
        {
            return formatter.ToUtc(localNow.Date.AddDays(dayOffset.Value) + (time ?? DefaultTime));
        }

        if (dateMatch.Success && ToDate(dateMatch, localNow) is { } date)
        {
            return formatter.ToUtc(date + (time ?? DefaultTime));
        }

        if (time is not null)
        {
            // A bare clock time means today, or tomorrow once today's slot has passed.
            var candidate = localNow.Date + time.Value;
            return formatter.ToUtc(candidate <= localNow ? candidate.AddDays(1) : candidate);
        }

        return null;
    }

    /// <summary>Handles "+2h" / "+45м" / "+3d" offsets from now.</summary>
    private static DateTime? TryParseRelative(string text, DateTime localNow)
    {
        var match = RelativeRegex().Match(text);
        if (!match.Success)
        {
            return null;
        }

        var amount = int.Parse(match.Groups["n"].Value, CultureInfo.InvariantCulture);
        return match.Groups["unit"].Value switch
        {
            "m" or "м" or "min" or "мин" => localNow.AddMinutes(amount),
            "h" or "ч" or "час" or "часа" or "часов" or "hour" or "hours" => localNow.AddHours(amount),
            "d" or "д" or "day" or "days" or "дн" or "дня" or "день" or "дней" => localNow.AddDays(amount),
            _ => null
        };
    }

    /// <summary>Removes a leading "today"/"tomorrow" word and reports the day offset it meant.</summary>
    private static (int? Offset, string Remainder) StripDayWord(string text)
    {
        var words = new (string Word, int Offset)[]
        {
            ("послезавтра", 2),
            ("завтра", 1),
            ("сегодня", 0),
            ("day after tomorrow", 2),
            ("tomorrow", 1),
            ("today", 0),
            ("tmr", 1)
        };

        foreach (var (word, offset) in words)
        {
            if (text.StartsWith(word, StringComparison.Ordinal))
            {
                return (offset, text[word.Length..].Trim());
            }
        }

        return (null, text);
    }

    /// <summary>
    /// Scans for the first token that is a valid clock time. The scan has to skip
    /// candidates rather than stop at the first one, because "25.12 18:30" offers
    /// "25.12" to the hh.mm pattern before it reaches the real time.
    /// </summary>
    private static TimeSpan? TryParseTime(string text)
    {
        foreach (Match match in TimeRegex().Matches(text))
        {
            var hour = int.Parse(match.Groups["h"].Value, CultureInfo.InvariantCulture);
            var minute = match.Groups["m"].Success
                ? int.Parse(match.Groups["m"].Value, CultureInfo.InvariantCulture)
                : 0;

            if (hour < 24 && minute < 60)
            {
                return new TimeSpan(hour, minute, 0);
            }
        }

        return null;
    }

    private static DateTime? ToDate(Match match, DateTime localNow)
    {
        var day = int.Parse(match.Groups["d"].Value, CultureInfo.InvariantCulture);
        var month = int.Parse(match.Groups["mo"].Value, CultureInfo.InvariantCulture);

        int year;
        if (match.Groups["y"].Success)
        {
            year = int.Parse(match.Groups["y"].Value, CultureInfo.InvariantCulture);
            if (year < 100)
            {
                year += 2000;
            }
        }
        else
        {
            // A day/month without a year means the next time that date comes round.
            year = localNow.Year;
            if (month < localNow.Month || (month == localNow.Month && day < localNow.Day))
            {
                year++;
            }
        }

        if (month is < 1 or > 12 || year is < 1970 or > 9999 || day < 1 || day > DateTime.DaysInMonth(year, month))
        {
            return null;
        }

        return new DateTime(year, month, day);
    }

    [GeneratedRegex(@"^\+\s*(?<n>\d{1,4})\s*(?<unit>[a-zа-я]+)$")]
    private static partial Regex RelativeRegex();

    [GeneratedRegex(@"(?<![\d.:])(?<h>\d{1,2})[:.](?<m>\d{2})(?![\d.:])")]
    private static partial Regex TimeRegex();

    [GeneratedRegex(@"(?<d>\d{1,2})[./-](?<mo>\d{1,2})(?:[./-](?<y>\d{2,4}))?")]
    private static partial Regex DateRegex();
}
