namespace TaskPlanner.Api.Services.Telegram;

/// <summary>
/// Opcodes carried by inline buttons. Telegram caps callback_data at 64 bytes, so the
/// verbs are short and task ids travel in "N" format (32 hex chars, no dashes) -
/// the longest payload, "tscs:&lt;id&gt;:tomorrow-eve", still fits comfortably.
/// </summary>
public static class TelegramCallbacks
{
    public const string Menu = "m";
    public const string NewTask = "n";
    public const string Search = "q";
    public const string Settings = "s";
    public const string SettingsToggleNotifications = "sn";
    public const string SettingsToggleOffset = "so";

    /// <summary>view:&lt;key&gt;:&lt;page&gt;</summary>
    public const string View = "v";

    public const string Task = "t";
    public const string ToggleDone = "td";
    public const string TogglePin = "tp";
    public const string PriorityMenu = "tpr";
    public const string PrioritySet = "tprs";
    public const string StatusMenu = "tst";
    public const string StatusSet = "tsts";
    public const string ScheduleMenu = "tsc";
    public const string ScheduleSet = "tscs";
    public const string EditMenu = "te";
    public const string EditTitle = "tet";
    public const string EditDescription = "ted";
    public const string DeleteMenu = "tdel";
    public const string DeleteConfirm = "tdelc";

    public static string For(string action, Guid taskId) => $"{action}:{taskId:N}";

    public static string For(string action, Guid taskId, string argument) => $"{action}:{taskId:N}:{argument}";

    public static string ForView(string viewKey, int page) => $"{View}:{viewKey}:{page}";

    public static string ForOffset(int minutes) => $"{SettingsToggleOffset}:{minutes}";

    /// <summary>Splits raw callback data into its verb and up to two arguments.</summary>
    public static (string Action, string? Arg1, string? Arg2) Parse(string data)
    {
        var parts = data.Split(':', 3);
        return (parts[0],
            parts.Length > 1 ? parts[1] : null,
            parts.Length > 2 ? parts[2] : null);
    }

    public static bool TryParseTaskId(string? raw, out Guid id) =>
        Guid.TryParseExact(raw, "N", out id);
}

/// <summary>Keys for the task lists the bot can render.</summary>
public static class TelegramViews
{
    public const string Today = "today";
    public const string Upcoming = "up";
    public const string Overdue = "over";
    public const string All = "all";
    public const string Pinned = "pin";
    public const string Completed = "done";
    public const string Search = "find";

    public const int PageSize = 6;
}

/// <summary>Codes behind the one-tap due-date buttons.</summary>
public static class TelegramSchedule
{
    public const string Plus15 = "15m";
    public const string Plus30 = "30m";
    public const string Plus1Hour = "1h";
    public const string Plus3Hours = "3h";
    public const string TodayEvening = "tod18";
    public const string TomorrowMorning = "tom9";
    public const string TomorrowEvening = "tom18";
    public const string NextWeek = "week";
    public const string Clear = "clear";
    public const string Custom = "custom";
}

/// <summary>Values for <see cref="Models.UserSettings.TelegramPendingAction"/>.</summary>
public static class TelegramPending
{
    public const string NewTitle = "new-title";
    public const string EditTitle = "edit-title";
    public const string EditDescription = "edit-desc";
    public const string EditDue = "edit-due";
    public const string Search = "search";
}
