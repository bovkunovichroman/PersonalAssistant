using TaskPlanner.Api.Models;
using TaskStatus = TaskPlanner.Api.Models.TaskStatus;

namespace TaskPlanner.Api.Services.Telegram;

/// <summary>Builds the inline keyboards behind every screen the bot shows.</summary>
public sealed class TelegramMenus
{
    /// <summary>Offsets the settings screen lets the user toggle, matching the web UI.</summary>
    public static readonly int[] ReminderOffsets = { 30, 15, 5, 0 };

    private readonly TelegramTexts _texts;
    private readonly TelegramFormatter _formatter;

    public TelegramMenus(TelegramTexts texts, TelegramFormatter formatter)
    {
        _texts = texts;
        _formatter = formatter;
    }

    public InlineKeyboard Main() => new InlineKeyboard()
        .Row(View(_texts.MenuToday, TelegramViews.Today), View(_texts.MenuUpcoming, TelegramViews.Upcoming))
        .Row(View(_texts.MenuOverdue, TelegramViews.Overdue), View(_texts.MenuAll, TelegramViews.All))
        .Row(View(_texts.MenuPinned, TelegramViews.Pinned), View(_texts.MenuCompleted, TelegramViews.Completed))
        .Row(new InlineButton(_texts.MenuNew, TelegramCallbacks.NewTask))
        .Row(new InlineButton(_texts.MenuSearch, TelegramCallbacks.Search),
             new InlineButton(_texts.MenuSettings, TelegramCallbacks.Settings));

    public InlineKeyboard List(IReadOnlyList<TaskItem> pageItems, string viewKey, int page, int pageCount)
    {
        var keyboard = new InlineKeyboard();

        foreach (var task in pageItems)
        {
            keyboard.Row(new InlineButton(
                _formatter.TaskButton(task),
                TelegramCallbacks.For(TelegramCallbacks.Task, task.Id)));
        }

        if (pageCount > 1)
        {
            var nav = new List<InlineButton>();

            if (page > 0)
            {
                nav.Add(new InlineButton(_texts.PrevPage, TelegramCallbacks.ForView(viewKey, page - 1)));
            }

            if (page < pageCount - 1)
            {
                nav.Add(new InlineButton(_texts.NextPage, TelegramCallbacks.ForView(viewKey, page + 1)));
            }

            keyboard.Row(nav.ToArray());
        }

        return keyboard.Row(new InlineButton(_texts.BackToMenu, TelegramCallbacks.Menu));
    }

    public InlineKeyboard Task(TaskItem task)
    {
        var isDone = task.Status == TaskStatus.Done;

        return new InlineKeyboard()
            .Row(new InlineButton(
                    isDone ? _texts.ActionReopen : _texts.ActionDone,
                    TelegramCallbacks.For(TelegramCallbacks.ToggleDone, task.Id)),
                 new InlineButton(_texts.ActionSchedule,
                    TelegramCallbacks.For(TelegramCallbacks.ScheduleMenu, task.Id)))
            .Row(new InlineButton(_texts.ActionPriority,
                    TelegramCallbacks.For(TelegramCallbacks.PriorityMenu, task.Id)),
                 new InlineButton(_texts.ActionStatus,
                    TelegramCallbacks.For(TelegramCallbacks.StatusMenu, task.Id)))
            .Row(new InlineButton(
                    task.IsPinned ? _texts.ActionUnpin : _texts.ActionPin,
                    TelegramCallbacks.For(TelegramCallbacks.TogglePin, task.Id)),
                 new InlineButton(_texts.ActionEdit,
                    TelegramCallbacks.For(TelegramCallbacks.EditMenu, task.Id)))
            .Row(new InlineButton(_texts.ActionDelete,
                    TelegramCallbacks.For(TelegramCallbacks.DeleteMenu, task.Id)))
            .Row(new InlineButton(_texts.BackToMenu, TelegramCallbacks.Menu));
    }

    public InlineKeyboard Schedule(Guid taskId) => new InlineKeyboard()
        .Row(Sched(taskId, _texts.SchedulePlus15, TelegramSchedule.Plus15),
             Sched(taskId, _texts.SchedulePlus30, TelegramSchedule.Plus30))
        .Row(Sched(taskId, _texts.SchedulePlus1H, TelegramSchedule.Plus1Hour),
             Sched(taskId, _texts.SchedulePlus3H, TelegramSchedule.Plus3Hours))
        .Row(Sched(taskId, _texts.ScheduleTonight, TelegramSchedule.TodayEvening),
             Sched(taskId, _texts.ScheduleTomorrow, TelegramSchedule.TomorrowMorning))
        .Row(Sched(taskId, _texts.ScheduleTomorrowEve, TelegramSchedule.TomorrowEvening),
             Sched(taskId, _texts.ScheduleNextWeek, TelegramSchedule.NextWeek))
        .Row(Sched(taskId, _texts.ScheduleCustom, TelegramSchedule.Custom),
             Sched(taskId, _texts.ScheduleClear, TelegramSchedule.Clear))
        .Row(BackToTask(taskId));

    public InlineKeyboard Priority(TaskItem task)
    {
        var buttons = Enum.GetValues<TaskPriority>().Select(priority => new InlineButton(
            $"{TelegramFormatter.PriorityEmoji(priority)} {_texts.PriorityName(priority)}"
                + (task.Priority == priority ? " ✓" : string.Empty),
            TelegramCallbacks.For(TelegramCallbacks.PrioritySet, task.Id, ((int)priority).ToString())));

        return new InlineKeyboard().Grid(buttons, 2).Row(BackToTask(task.Id));
    }

    public InlineKeyboard Status(TaskItem task)
    {
        var buttons = Enum.GetValues<TaskStatus>().Select(status => new InlineButton(
            $"{TelegramFormatter.StatusEmoji(status)} {_texts.StatusName(status)}"
                + (task.Status == status ? " ✓" : string.Empty),
            TelegramCallbacks.For(TelegramCallbacks.StatusSet, task.Id, ((int)status).ToString())));

        return new InlineKeyboard().Grid(buttons, 1).Row(BackToTask(task.Id));
    }

    public InlineKeyboard Edit(Guid taskId) => new InlineKeyboard()
        .Row(new InlineButton(_texts.ActionEditTitle, TelegramCallbacks.For(TelegramCallbacks.EditTitle, taskId)))
        .Row(new InlineButton(_texts.ActionEditDescription, TelegramCallbacks.For(TelegramCallbacks.EditDescription, taskId)))
        .Row(BackToTask(taskId));

    public InlineKeyboard DeleteConfirm(Guid taskId) => new InlineKeyboard()
        .Row(new InlineButton(_texts.DeleteYes, TelegramCallbacks.For(TelegramCallbacks.DeleteConfirm, taskId)))
        .Row(BackToTask(taskId));

    public InlineKeyboard Settings(UserSettings settings)
    {
        var keyboard = new InlineKeyboard()
            .Row(new InlineButton(
                settings.TelegramNotificationsEnabled ? _texts.SettingsToggleOff : _texts.SettingsToggleOn,
                TelegramCallbacks.SettingsToggleNotifications));

        var selected = settings.TelegramReminderOffsetsMinutes.ToHashSet();
        var offsets = ReminderOffsets.Select(minutes => new InlineButton(
            (selected.Contains(minutes) ? "☑️ " : "▫️ ") + OffsetLabel(minutes),
            TelegramCallbacks.ForOffset(minutes)));

        return keyboard.Grid(offsets, 2).Row(new InlineButton(_texts.BackToMenu, TelegramCallbacks.Menu));
    }

    /// <summary>Buttons attached to a reminder so it can be acted on without opening the menu.</summary>
    public InlineKeyboard Reminder(TaskItem task) => new InlineKeyboard()
        .Row(new InlineButton(_texts.ActionDone, TelegramCallbacks.For(TelegramCallbacks.ToggleDone, task.Id)))
        .Row(Sched(task.Id, _texts.SchedulePlus15, TelegramSchedule.Plus15),
             Sched(task.Id, _texts.SchedulePlus1H, TelegramSchedule.Plus1Hour))
        .Row(new InlineButton(_texts.ActionSchedule, TelegramCallbacks.For(TelegramCallbacks.ScheduleMenu, task.Id)),
             new InlineButton(_texts.MenuSettings, TelegramCallbacks.Settings));

    public InlineKeyboard CancelOnly() => new InlineKeyboard()
        .Row(new InlineButton(_texts.Cancel, TelegramCallbacks.Menu));

    public InlineKeyboard BackToMenuOnly() => new InlineKeyboard()
        .Row(new InlineButton(_texts.BackToMenu, TelegramCallbacks.Menu));

    public string OffsetLabel(int minutes) =>
        minutes == 0 ? _texts.OffsetAtDue : string.Format(_texts.OffsetMinutes, minutes);

    private InlineButton BackToTask(Guid taskId) =>
        new(_texts.BackToTask, TelegramCallbacks.For(TelegramCallbacks.Task, taskId));

    private static InlineButton Sched(Guid taskId, string label, string code) =>
        new(label, TelegramCallbacks.For(TelegramCallbacks.ScheduleSet, taskId, code));

    private static InlineButton View(string label, string viewKey) =>
        new(label, TelegramCallbacks.ForView(viewKey, 0));
}
