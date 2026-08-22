using TaskPlanner.Api.Models;
using TaskStatus = TaskPlanner.Api.Models.TaskStatus;

namespace TaskPlanner.Api.Services.Telegram;

/// <summary>
/// Every string the bot can say, in the two languages the app supports.
/// Picked once per update from <see cref="UserSettings.Language"/>.
/// </summary>
public sealed class TelegramTexts
{
    public static readonly TelegramTexts Ru = new()
    {
        Culture = "ru-RU",

        Linked = "✅ Готово! Task Planner будет присылать сюда напоминания.\n\nНажмите /menu, чтобы открыть меню.",
        NotLinked = "Этот чат не подключён к Task Planner. Откройте настройки в приложении и подключите бота заново.",
        LinkCodeWrong = "Не тот код. Откройте «Настройки → Уведомления в Telegram» и нажмите «Подключить».",

        MenuTitle = "<b>Task Planner</b>\nЧто открыть?",
        MenuToday = "📅 Сегодня",
        MenuUpcoming = "🗓 Ближайшие",
        MenuOverdue = "🔥 Просрочено",
        MenuAll = "📋 Все",
        MenuPinned = "📌 Закреплённые",
        MenuCompleted = "✅ Выполненные",
        MenuNew = "➕ Новая задача",
        MenuSearch = "🔍 Поиск",
        MenuSettings = "⚙️ Настройки",

        Back = "‹ Назад",
        BackToMenu = "‹ Меню",
        BackToTask = "‹ К задаче",
        Cancel = "✖️ Отмена",
        Cancelled = "Отменено.",
        PrevPage = "‹",
        NextPage = "›",
        Refresh = "🔄 Обновить",

        TitleToday = "📅 <b>Сегодня</b>",
        TitleUpcoming = "🗓 <b>Ближайшие</b>",
        TitleOverdue = "🔥 <b>Просрочено</b>",
        TitleAll = "📋 <b>Все задачи</b>",
        TitlePinned = "📌 <b>Закреплённые</b>",
        TitleCompleted = "✅ <b>Выполненные</b>",
        TitleSearch = "🔍 <b>Найдено по запросу</b>",

        EmptyList = "Здесь пусто.",
        PageOf = "Стр. {0}/{1} · всего {2}",

        Description = "Описание",
        NoDescription = "без описания",
        Due = "Срок",
        NoDue = "срок не задан",
        Priority = "Важность",
        Status = "Статус",
        Tags = "Теги",
        Pinned = "📌 Закреплена",
        CreatedAt = "Создана",
        CompletedAt = "Выполнена",

        ActionDone = "✅ Выполнено",
        ActionReopen = "↩️ Вернуть в работу",
        ActionStatus = "📊 Статус",
        ActionPriority = "❗️ Важность",
        ActionSchedule = "⏰ Срок",
        ActionPin = "📌 Закрепить",
        ActionUnpin = "📌 Открепить",
        ActionEdit = "✏️ Изменить",
        ActionDelete = "🗑 Удалить",
        ActionEditTitle = "✏️ Название",
        ActionEditDescription = "📝 Описание",

        SchedulePrompt = "Когда напомнить?",
        SchedulePlus15 = "+15 мин",
        SchedulePlus30 = "+30 мин",
        SchedulePlus1H = "+1 час",
        SchedulePlus3H = "+3 часа",
        ScheduleTonight = "Сегодня 18:00",
        ScheduleTomorrow = "Завтра 09:00",
        ScheduleTomorrowEve = "Завтра 18:00",
        ScheduleNextWeek = "Через неделю",
        ScheduleClear = "🚫 Убрать срок",
        ScheduleCustom = "⌨️ Своя дата",

        PromptNewTitle = "Отправьте название новой задачи одним сообщением.",
        PromptEditTitle = "Отправьте новое название задачи.",
        PromptEditDescription = "Отправьте новое описание. Чтобы стереть описание, отправьте «-».",
        PromptSearch = "Что искать? Отправьте слово или фразу.",
        PromptCustomDue = "Отправьте дату и время. Например:\n<code>25.12 18:30</code>\n<code>18:00</code> (сегодня)\n<code>завтра 9:00</code>\n<code>+2ч</code> или <code>+45м</code>",
        BadDate = "Не понял дату. Попробуйте «25.12 18:30», «завтра 9:00» или «+2ч».",

        DeleteConfirm = "Удалить задачу безвозвратно?",
        DeleteYes = "🗑 Да, удалить",
        Deleted = "Задача удалена.",
        TaskGone = "Задача больше не существует.",

        SavedDone = "Отмечено выполненным",
        SavedReopened = "Возвращено в работу",
        SavedPinned = "Закреплено",
        SavedUnpinned = "Откреплено",
        SavedPriority = "Важность обновлена",
        SavedStatus = "Статус обновлён",
        SavedDue = "Срок обновлён",
        SavedCleared = "Срок убран",
        Created = "Задача создана",

        SettingsTitle = "⚙️ <b>Настройки</b>",
        SettingsNotifications = "Напоминания",
        SettingsOffsets = "Напоминать за",
        SettingsTimeZone = "Часовой пояс",
        SettingsOn = "включены",
        SettingsOff = "выключены",
        SettingsToggleOn = "🔔 Включить напоминания",
        SettingsToggleOff = "🔕 Выключить напоминания",
        OffsetAtDue = "в срок",
        OffsetMinutes = "за {0} мин",
        OffsetNone = "не выбрано",

        Help = "<b>Task Planner</b>\n\n"
               + "/menu — меню\n"
               + "/today — задачи на сегодня\n"
               + "/upcoming — ближайшие\n"
               + "/overdue — просроченные\n"
               + "/all — все задачи\n"
               + "/new Название — быстро создать задачу\n"
               + "/find слово — поиск\n"
               + "/settings — настройки напоминаний\n"
               + "/help — эта справка\n\n"
               + "Можно просто прислать текст — он станет новой задачей.",

        UnknownCommand = "Не знаю такой команды. /help покажет список.",
        QuickAddHint = "Создано из сообщения. Задайте срок кнопкой «⏰ Срок».",

        ReminderDueNow = "🔔 <b>Пора выполнять</b>",
        ReminderInMinutes = "⏰ <b>Через {0} мин</b>",
        Overdue = "просрочено на {0}",
        InTime = "через {0}",
        JustNow = "меньше минуты"
    };

    public static readonly TelegramTexts En = new()
    {
        Culture = "en-GB",

        Linked = "✅ Connected! Task Planner will send reminders here.\n\nTap /menu to open the menu.",
        NotLinked = "This chat is not connected to Task Planner. Open the app settings and link the bot again.",
        LinkCodeWrong = "Wrong code. Open Settings → Telegram notifications and tap Connect.",

        MenuTitle = "<b>Task Planner</b>\nWhat would you like to open?",
        MenuToday = "📅 Today",
        MenuUpcoming = "🗓 Upcoming",
        MenuOverdue = "🔥 Overdue",
        MenuAll = "📋 All",
        MenuPinned = "📌 Pinned",
        MenuCompleted = "✅ Completed",
        MenuNew = "➕ New task",
        MenuSearch = "🔍 Search",
        MenuSettings = "⚙️ Settings",

        Back = "‹ Back",
        BackToMenu = "‹ Menu",
        BackToTask = "‹ To task",
        Cancel = "✖️ Cancel",
        Cancelled = "Cancelled.",
        PrevPage = "‹",
        NextPage = "›",
        Refresh = "🔄 Refresh",

        TitleToday = "📅 <b>Today</b>",
        TitleUpcoming = "🗓 <b>Upcoming</b>",
        TitleOverdue = "🔥 <b>Overdue</b>",
        TitleAll = "📋 <b>All tasks</b>",
        TitlePinned = "📌 <b>Pinned</b>",
        TitleCompleted = "✅ <b>Completed</b>",
        TitleSearch = "🔍 <b>Search results</b>",

        EmptyList = "Nothing here.",
        PageOf = "Page {0}/{1} · {2} total",

        Description = "Description",
        NoDescription = "no description",
        Due = "Due",
        NoDue = "no due date",
        Priority = "Priority",
        Status = "Status",
        Tags = "Tags",
        Pinned = "📌 Pinned",
        CreatedAt = "Created",
        CompletedAt = "Completed",

        ActionDone = "✅ Done",
        ActionReopen = "↩️ Reopen",
        ActionStatus = "📊 Status",
        ActionPriority = "❗️ Priority",
        ActionSchedule = "⏰ Due date",
        ActionPin = "📌 Pin",
        ActionUnpin = "📌 Unpin",
        ActionEdit = "✏️ Edit",
        ActionDelete = "🗑 Delete",
        ActionEditTitle = "✏️ Title",
        ActionEditDescription = "📝 Description",

        SchedulePrompt = "When should I remind you?",
        SchedulePlus15 = "+15 min",
        SchedulePlus30 = "+30 min",
        SchedulePlus1H = "+1 hour",
        SchedulePlus3H = "+3 hours",
        ScheduleTonight = "Today 18:00",
        ScheduleTomorrow = "Tomorrow 09:00",
        ScheduleTomorrowEve = "Tomorrow 18:00",
        ScheduleNextWeek = "In a week",
        ScheduleClear = "🚫 Clear due date",
        ScheduleCustom = "⌨️ Custom date",

        PromptNewTitle = "Send the title of the new task in one message.",
        PromptEditTitle = "Send the new task title.",
        PromptEditDescription = "Send the new description. Send “-” to clear it.",
        PromptSearch = "What should I look for? Send a word or phrase.",
        PromptCustomDue = "Send a date and time. For example:\n<code>25.12 18:30</code>\n<code>18:00</code> (today)\n<code>tomorrow 9:00</code>\n<code>+2h</code> or <code>+45m</code>",
        BadDate = "I could not read that date. Try “25.12 18:30”, “tomorrow 9:00” or “+2h”.",

        DeleteConfirm = "Delete this task permanently?",
        DeleteYes = "🗑 Yes, delete",
        Deleted = "Task deleted.",
        TaskGone = "That task no longer exists.",

        SavedDone = "Marked as done",
        SavedReopened = "Moved back to in progress",
        SavedPinned = "Pinned",
        SavedUnpinned = "Unpinned",
        SavedPriority = "Priority updated",
        SavedStatus = "Status updated",
        SavedDue = "Due date updated",
        SavedCleared = "Due date cleared",
        Created = "Task created",

        SettingsTitle = "⚙️ <b>Settings</b>",
        SettingsNotifications = "Reminders",
        SettingsOffsets = "Remind me",
        SettingsTimeZone = "Time zone",
        SettingsOn = "on",
        SettingsOff = "off",
        SettingsToggleOn = "🔔 Turn reminders on",
        SettingsToggleOff = "🔕 Turn reminders off",
        OffsetAtDue = "at due time",
        OffsetMinutes = "{0} min before",
        OffsetNone = "nothing selected",

        Help = "<b>Task Planner</b>\n\n"
               + "/menu — the menu\n"
               + "/today — tasks due today\n"
               + "/upcoming — upcoming tasks\n"
               + "/overdue — overdue tasks\n"
               + "/all — every task\n"
               + "/new Title — quickly create a task\n"
               + "/find word — search\n"
               + "/settings — reminder settings\n"
               + "/help — this help\n\n"
               + "You can also just send text and it becomes a new task.",

        UnknownCommand = "I do not know that command. /help lists them all.",
        QuickAddHint = "Created from your message. Set a due date with “⏰ Due date”.",

        ReminderDueNow = "🔔 <b>Due now</b>",
        ReminderInMinutes = "⏰ <b>In {0} min</b>",
        Overdue = "{0} overdue",
        InTime = "in {0}",
        JustNow = "less than a minute"
    };

    public static TelegramTexts For(string language) =>
        string.Equals(language, "en", StringComparison.OrdinalIgnoreCase) ? En : Ru;

    public string Culture { get; init; } = "ru-RU";

    public string Linked { get; init; } = string.Empty;
    public string NotLinked { get; init; } = string.Empty;
    public string LinkCodeWrong { get; init; } = string.Empty;

    public string MenuTitle { get; init; } = string.Empty;
    public string MenuToday { get; init; } = string.Empty;
    public string MenuUpcoming { get; init; } = string.Empty;
    public string MenuOverdue { get; init; } = string.Empty;
    public string MenuAll { get; init; } = string.Empty;
    public string MenuPinned { get; init; } = string.Empty;
    public string MenuCompleted { get; init; } = string.Empty;
    public string MenuNew { get; init; } = string.Empty;
    public string MenuSearch { get; init; } = string.Empty;
    public string MenuSettings { get; init; } = string.Empty;

    public string Back { get; init; } = string.Empty;
    public string BackToMenu { get; init; } = string.Empty;
    public string BackToTask { get; init; } = string.Empty;
    public string Cancel { get; init; } = string.Empty;
    public string Cancelled { get; init; } = string.Empty;
    public string PrevPage { get; init; } = string.Empty;
    public string NextPage { get; init; } = string.Empty;
    public string Refresh { get; init; } = string.Empty;

    public string TitleToday { get; init; } = string.Empty;
    public string TitleUpcoming { get; init; } = string.Empty;
    public string TitleOverdue { get; init; } = string.Empty;
    public string TitleAll { get; init; } = string.Empty;
    public string TitlePinned { get; init; } = string.Empty;
    public string TitleCompleted { get; init; } = string.Empty;
    public string TitleSearch { get; init; } = string.Empty;

    public string EmptyList { get; init; } = string.Empty;
    public string PageOf { get; init; } = string.Empty;

    public string Description { get; init; } = string.Empty;
    public string NoDescription { get; init; } = string.Empty;
    public string Due { get; init; } = string.Empty;
    public string NoDue { get; init; } = string.Empty;
    public string Priority { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public string Tags { get; init; } = string.Empty;
    public string Pinned { get; init; } = string.Empty;
    public string CreatedAt { get; init; } = string.Empty;
    public string CompletedAt { get; init; } = string.Empty;

    public string ActionDone { get; init; } = string.Empty;
    public string ActionReopen { get; init; } = string.Empty;
    public string ActionStatus { get; init; } = string.Empty;
    public string ActionPriority { get; init; } = string.Empty;
    public string ActionSchedule { get; init; } = string.Empty;
    public string ActionPin { get; init; } = string.Empty;
    public string ActionUnpin { get; init; } = string.Empty;
    public string ActionEdit { get; init; } = string.Empty;
    public string ActionDelete { get; init; } = string.Empty;
    public string ActionEditTitle { get; init; } = string.Empty;
    public string ActionEditDescription { get; init; } = string.Empty;

    public string SchedulePrompt { get; init; } = string.Empty;
    public string SchedulePlus15 { get; init; } = string.Empty;
    public string SchedulePlus30 { get; init; } = string.Empty;
    public string SchedulePlus1H { get; init; } = string.Empty;
    public string SchedulePlus3H { get; init; } = string.Empty;
    public string ScheduleTonight { get; init; } = string.Empty;
    public string ScheduleTomorrow { get; init; } = string.Empty;
    public string ScheduleTomorrowEve { get; init; } = string.Empty;
    public string ScheduleNextWeek { get; init; } = string.Empty;
    public string ScheduleClear { get; init; } = string.Empty;
    public string ScheduleCustom { get; init; } = string.Empty;

    public string PromptNewTitle { get; init; } = string.Empty;
    public string PromptEditTitle { get; init; } = string.Empty;
    public string PromptEditDescription { get; init; } = string.Empty;
    public string PromptSearch { get; init; } = string.Empty;
    public string PromptCustomDue { get; init; } = string.Empty;
    public string BadDate { get; init; } = string.Empty;

    public string DeleteConfirm { get; init; } = string.Empty;
    public string DeleteYes { get; init; } = string.Empty;
    public string Deleted { get; init; } = string.Empty;
    public string TaskGone { get; init; } = string.Empty;

    public string SavedDone { get; init; } = string.Empty;
    public string SavedReopened { get; init; } = string.Empty;
    public string SavedPinned { get; init; } = string.Empty;
    public string SavedUnpinned { get; init; } = string.Empty;
    public string SavedPriority { get; init; } = string.Empty;
    public string SavedStatus { get; init; } = string.Empty;
    public string SavedDue { get; init; } = string.Empty;
    public string SavedCleared { get; init; } = string.Empty;
    public string Created { get; init; } = string.Empty;

    public string SettingsTitle { get; init; } = string.Empty;
    public string SettingsNotifications { get; init; } = string.Empty;
    public string SettingsOffsets { get; init; } = string.Empty;
    public string SettingsTimeZone { get; init; } = string.Empty;
    public string SettingsOn { get; init; } = string.Empty;
    public string SettingsOff { get; init; } = string.Empty;
    public string SettingsToggleOn { get; init; } = string.Empty;
    public string SettingsToggleOff { get; init; } = string.Empty;
    public string OffsetAtDue { get; init; } = string.Empty;
    public string OffsetMinutes { get; init; } = string.Empty;
    public string OffsetNone { get; init; } = string.Empty;

    public string Help { get; init; } = string.Empty;
    public string UnknownCommand { get; init; } = string.Empty;
    public string QuickAddHint { get; init; } = string.Empty;

    public string ReminderDueNow { get; init; } = string.Empty;
    public string ReminderInMinutes { get; init; } = string.Empty;
    public string Overdue { get; init; } = string.Empty;
    public string InTime { get; init; } = string.Empty;
    public string JustNow { get; init; } = string.Empty;

    public string PriorityName(TaskPriority priority) => (this == En, priority) switch
    {
        (true, TaskPriority.Low) => "Low",
        (true, TaskPriority.Medium) => "Medium",
        (true, TaskPriority.High) => "High",
        (true, _) => "Urgent",
        (false, TaskPriority.Low) => "Низкая",
        (false, TaskPriority.Medium) => "Обычная",
        (false, TaskPriority.High) => "Высокая",
        (false, _) => "Срочная"
    };

    public string StatusName(TaskStatus status) => (this == En, status) switch
    {
        (true, TaskStatus.Todo) => "To do",
        (true, TaskStatus.InProgress) => "In progress",
        (true, _) => "Done",
        (false, TaskStatus.Todo) => "К выполнению",
        (false, TaskStatus.InProgress) => "В работе",
        (false, _) => "Выполнена"
    };

    /// <summary>Compact duration used by the relative "in 2 h 15 min" hints.</summary>
    public string Duration(TimeSpan span)
    {
        var totalMinutes = (int)Math.Round(span.TotalMinutes);
        if (totalMinutes < 1)
        {
            return JustNow;
        }

        var isEn = this == En;
        var days = totalMinutes / 1440;
        var hours = totalMinutes % 1440 / 60;
        var minutes = totalMinutes % 60;

        if (days > 0)
        {
            return hours > 0
                ? $"{days} {(isEn ? "d" : "д")} {hours} {(isEn ? "h" : "ч")}"
                : $"{days} {(isEn ? "d" : "д")}";
        }

        if (hours > 0)
        {
            return minutes > 0
                ? $"{hours} {(isEn ? "h" : "ч")} {minutes} {(isEn ? "min" : "мин")}"
                : $"{hours} {(isEn ? "h" : "ч")}";
        }

        return $"{minutes} {(isEn ? "min" : "мин")}";
    }
}
