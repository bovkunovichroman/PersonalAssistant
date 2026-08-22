using Microsoft.EntityFrameworkCore;
using TaskPlanner.Api.Data;
using TaskPlanner.Api.Models;
using TaskStatus = TaskPlanner.Api.Models.TaskStatus;

namespace TaskPlanner.Api.Services.Telegram;

/// <summary>
/// Turns one Telegram update into a screen. Commands and button taps route through the
/// same screen builders, so a list looks identical whether it was reached with /today
/// or by tapping "Today" - the only difference is that a tap edits the existing message
/// in place while a command posts a new one.
/// </summary>
public class TelegramUpdateHandler
{
    private readonly PlannerDbContext _db;
    private readonly ITelegramClient _client;
    private readonly ILogger<TelegramUpdateHandler> _logger;

    public TelegramUpdateHandler(PlannerDbContext db, ITelegramClient client, ILogger<TelegramUpdateHandler> logger)
    {
        _db = db;
        _client = client;
        _logger = logger;
    }

    private sealed record Screen(string Text, InlineKeyboard? Keyboard);

    private sealed record BotContext(
        UserSettings Settings,
        TelegramTexts Texts,
        TelegramFormatter Formatter,
        TelegramMenus Menus,
        string Token,
        string ChatId,
        DateTime NowUtc);

    public async Task HandleAsync(TelegramUpdate update, CancellationToken ct)
    {
        var settings = await _db.UserSettings.FirstOrDefaultAsync(ct);
        if (settings is null)
        {
            return;
        }

        // Recorded before processing and saved in the finally block, so an update that
        // throws is not replayed forever on the next poll.
        settings.TelegramLastUpdateId = Math.Max(settings.TelegramLastUpdateId, update.UpdateId);

        try
        {
            await ProcessAsync(settings, update, ct);
        }
        finally
        {
            settings.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync(CancellationToken.None);
        }
    }

    private async Task ProcessAsync(UserSettings settings, TelegramUpdate update, CancellationToken ct)
    {
        if (settings.TelegramBotToken is null)
        {
            return;
        }

        var chatId = update.Message?.ChatId ?? update.Callback?.ChatId;
        if (chatId is null)
        {
            return;
        }

        if (!string.Equals(settings.TelegramChatId, chatId, StringComparison.Ordinal))
        {
            await HandleUnlinkedChatAsync(settings, update, chatId, ct);
            return;
        }

        var texts = TelegramTexts.For(settings.Language);
        var formatter = new TelegramFormatter(texts, TelegramFormatter.ResolveZone(settings.TimeZoneId));
        var context = new BotContext(
            settings, texts, formatter, new TelegramMenus(texts, formatter),
            settings.TelegramBotToken, chatId, DateTime.UtcNow);

        if (update.Callback is not null)
        {
            await HandleCallbackAsync(context, update.Callback, ct);
        }
        else if (update.Message is not null)
        {
            await HandleMessageAsync(context, update.Message, ct);
        }
    }

    // ------------------------------------------------------------------ linking

    /// <summary>
    /// The only thing an unlinked chat may do is present the six-digit code the
    /// Settings sheet is showing; anything else gets a short refusal.
    /// </summary>
    private async Task HandleUnlinkedChatAsync(
        UserSettings settings, TelegramUpdate update, string chatId, CancellationToken ct)
    {
        var texts = TelegramTexts.For(settings.Language);
        var text = update.Message?.Text?.Trim();

        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        var codePending = !string.IsNullOrEmpty(settings.TelegramLinkCode)
                          && settings.TelegramLinkCodeExpiresAt > DateTime.UtcNow;

        var candidate = text.TrimStart('/');
        if (candidate.StartsWith("start ", StringComparison.OrdinalIgnoreCase))
        {
            candidate = candidate["start ".Length..].Trim();
        }

        if (codePending && candidate.Equals(settings.TelegramLinkCode, StringComparison.OrdinalIgnoreCase))
        {
            settings.TelegramChatId = chatId;
            settings.TelegramLinkCode = null;
            settings.TelegramLinkCodeExpiresAt = null;
            settings.TelegramPendingAction = null;
            settings.TelegramPendingTaskId = null;
            settings.UpdatedAt = DateTime.UtcNow;

            await _client.SetMyCommandsAsync(settings.TelegramBotToken!, BotCommands(texts), ct);
            await _client.SendMessageAsync(settings.TelegramBotToken!, chatId, texts.Linked, null, ct);
            return;
        }

        await _client.SendMessageAsync(
            settings.TelegramBotToken!, chatId,
            codePending ? texts.LinkCodeWrong : texts.NotLinked, null, ct);
    }

    public static IReadOnlyList<TelegramBotCommand> BotCommands(TelegramTexts texts) => texts == TelegramTexts.En
        ? new[]
        {
            new TelegramBotCommand("menu", "Open the menu"),
            new TelegramBotCommand("today", "Tasks due today"),
            new TelegramBotCommand("upcoming", "Upcoming tasks"),
            new TelegramBotCommand("overdue", "Overdue tasks"),
            new TelegramBotCommand("all", "Every task"),
            new TelegramBotCommand("new", "Create a task"),
            new TelegramBotCommand("find", "Search tasks"),
            new TelegramBotCommand("settings", "Reminder settings"),
            new TelegramBotCommand("help", "Show help")
        }
        : new[]
        {
            new TelegramBotCommand("menu", "Открыть меню"),
            new TelegramBotCommand("today", "Задачи на сегодня"),
            new TelegramBotCommand("upcoming", "Ближайшие задачи"),
            new TelegramBotCommand("overdue", "Просроченные задачи"),
            new TelegramBotCommand("all", "Все задачи"),
            new TelegramBotCommand("new", "Создать задачу"),
            new TelegramBotCommand("find", "Поиск по задачам"),
            new TelegramBotCommand("settings", "Настройки напоминаний"),
            new TelegramBotCommand("help", "Справка")
        };

    // ------------------------------------------------------------------ messages

    private async Task HandleMessageAsync(BotContext context, TelegramIncomingMessage message, CancellationToken ct)
    {
        var text = message.Text?.Trim();
        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        if (text.StartsWith('/'))
        {
            // A command always wins over a half-finished prompt, so /menu is a way out.
            ClearPending(context.Settings);
            await HandleCommandAsync(context, text, ct);
            return;
        }

        if (!string.IsNullOrEmpty(context.Settings.TelegramPendingAction))
        {
            await HandlePendingAsync(context, context.Settings.TelegramPendingAction!, text, ct);
            return;
        }

        // Plain text with nothing pending is the fastest way to capture a task.
        var task = await CreateTaskAsync(text, ct);
        await SendScreenAsync(context, await TaskScreenAsync(context, task.Id, context.Texts.QuickAddHint, ct), ct);
    }

    private async Task HandleCommandAsync(BotContext context, string text, CancellationToken ct)
    {
        var space = text.IndexOf(' ');
        var command = (space < 0 ? text : text[..space]).TrimStart('/').ToLowerInvariant();
        var argument = space < 0 ? string.Empty : text[(space + 1)..].Trim();

        // Group chats address commands as /menu@my_bot.
        var at = command.IndexOf('@');
        if (at >= 0)
        {
            command = command[..at];
        }

        switch (command)
        {
            case "start":
            case "menu":
                await SendScreenAsync(context, MenuScreen(context), ct);
                return;

            case "today":
                await SendScreenAsync(context, await ListScreenAsync(context, TelegramViews.Today, 0, ct), ct);
                return;

            case "upcoming":
                await SendScreenAsync(context, await ListScreenAsync(context, TelegramViews.Upcoming, 0, ct), ct);
                return;

            case "overdue":
                await SendScreenAsync(context, await ListScreenAsync(context, TelegramViews.Overdue, 0, ct), ct);
                return;

            case "all":
                await SendScreenAsync(context, await ListScreenAsync(context, TelegramViews.All, 0, ct), ct);
                return;

            case "pinned":
                await SendScreenAsync(context, await ListScreenAsync(context, TelegramViews.Pinned, 0, ct), ct);
                return;

            case "completed":
                await SendScreenAsync(context, await ListScreenAsync(context, TelegramViews.Completed, 0, ct), ct);
                return;

            case "new":
                if (argument.Length == 0)
                {
                    StartPending(context.Settings, TelegramPending.NewTitle, null);
                    await SendAsync(context, context.Texts.PromptNewTitle, context.Menus.CancelOnly(), ct);
                    return;
                }

                var created = await CreateTaskAsync(argument, ct);
                await SendScreenAsync(context, await TaskScreenAsync(context, created.Id, context.Texts.Created, ct), ct);
                return;

            case "find":
                if (argument.Length == 0)
                {
                    StartPending(context.Settings, TelegramPending.Search, null);
                    await SendAsync(context, context.Texts.PromptSearch, context.Menus.CancelOnly(), ct);
                    return;
                }

                context.Settings.TelegramLastSearch = Truncate(argument, 100);
                await SendScreenAsync(context, await ListScreenAsync(context, TelegramViews.Search, 0, ct), ct);
                return;

            case "settings":
                await SendScreenAsync(context, SettingsScreen(context), ct);
                return;

            case "help":
                await SendAsync(context, context.Texts.Help, context.Menus.BackToMenuOnly(), ct);
                return;

            default:
                await SendAsync(context, context.Texts.UnknownCommand, context.Menus.BackToMenuOnly(), ct);
                return;
        }
    }

    /// <summary>Consumes the text the bot was waiting for after a prompt.</summary>
    private async Task HandlePendingAsync(BotContext context, string pending, string text, CancellationToken ct)
    {
        var settings = context.Settings;
        var taskId = settings.TelegramPendingTaskId;

        switch (pending)
        {
            case TelegramPending.NewTitle:
            {
                ClearPending(settings);
                var task = await CreateTaskAsync(text, ct);
                await SendScreenAsync(context, await TaskScreenAsync(context, task.Id, context.Texts.Created, ct), ct);
                return;
            }

            case TelegramPending.Search:
            {
                ClearPending(settings);
                settings.TelegramLastSearch = Truncate(text, 100);
                await SendScreenAsync(context, await ListScreenAsync(context, TelegramViews.Search, 0, ct), ct);
                return;
            }

            case TelegramPending.EditTitle when taskId is not null:
            {
                var task = await LoadTaskAsync(taskId.Value, ct);
                ClearPending(settings);

                if (task is null)
                {
                    await SendAsync(context, context.Texts.TaskGone, context.Menus.BackToMenuOnly(), ct);
                    return;
                }

                task.Title = Truncate(text, 300);
                task.UpdatedAt = DateTime.UtcNow;
                await SendScreenAsync(context, await TaskScreenAsync(context, task.Id, null, ct), ct);
                return;
            }

            case TelegramPending.EditDescription when taskId is not null:
            {
                var task = await LoadTaskAsync(taskId.Value, ct);
                ClearPending(settings);

                if (task is null)
                {
                    await SendAsync(context, context.Texts.TaskGone, context.Menus.BackToMenuOnly(), ct);
                    return;
                }

                task.Description = text == "-" ? null : Truncate(text, 20000);
                task.UpdatedAt = DateTime.UtcNow;
                await SendScreenAsync(context, await TaskScreenAsync(context, task.Id, null, ct), ct);
                return;
            }

            case TelegramPending.EditDue when taskId is not null:
            {
                var parsed = TelegramDateParser.TryParse(text, context.Formatter, context.NowUtc);
                if (parsed is null)
                {
                    // Keep the prompt open so the user can simply try another wording.
                    await SendAsync(context, context.Texts.BadDate, context.Menus.CancelOnly(), ct);
                    return;
                }

                var task = await LoadTaskAsync(taskId.Value, ct);
                ClearPending(settings);

                if (task is null)
                {
                    await SendAsync(context, context.Texts.TaskGone, context.Menus.BackToMenuOnly(), ct);
                    return;
                }

                await SetDueDateAsync(task, parsed, ct);
                await SendScreenAsync(context, await TaskScreenAsync(context, task.Id, context.Texts.SavedDue, ct), ct);
                return;
            }

            default:
                ClearPending(settings);
                await SendScreenAsync(context, MenuScreen(context), ct);
                return;
        }
    }

    // ------------------------------------------------------------------ callbacks

    private async Task HandleCallbackAsync(BotContext context, TelegramCallbackQuery callback, CancellationToken ct)
    {
        var (action, arg1, arg2) = TelegramCallbacks.Parse(callback.Data);
        string? toast = null;

        try
        {
            toast = await RouteCallbackAsync(context, callback, action, arg1, arg2, ct);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            _logger.LogError(ex, "Telegram callback {Data} failed.", callback.Data);
        }

        await _client.AnswerCallbackAsync(context.Token, callback.Id, toast, false, ct);
    }

    private async Task<string?> RouteCallbackAsync(
        BotContext context, TelegramCallbackQuery callback, string action, string? arg1, string? arg2, CancellationToken ct)
    {
        var settings = context.Settings;

        switch (action)
        {
            case TelegramCallbacks.Menu:
                ClearPending(settings);
                await EditScreenAsync(context, callback, MenuScreen(context), ct);
                return null;

            case TelegramCallbacks.View:
            {
                var page = int.TryParse(arg2, out var parsed) ? parsed : 0;
                await EditScreenAsync(context, callback, await ListScreenAsync(context, arg1 ?? TelegramViews.All, page, ct), ct);
                return null;
            }

            case TelegramCallbacks.NewTask:
                StartPending(settings, TelegramPending.NewTitle, null);
                await EditAsync(context, callback, context.Texts.PromptNewTitle, context.Menus.CancelOnly(), ct);
                return null;

            case TelegramCallbacks.Search:
                StartPending(settings, TelegramPending.Search, null);
                await EditAsync(context, callback, context.Texts.PromptSearch, context.Menus.CancelOnly(), ct);
                return null;

            case TelegramCallbacks.Settings:
                ClearPending(settings);
                await EditScreenAsync(context, callback, SettingsScreen(context), ct);
                return null;

            case TelegramCallbacks.SettingsToggleNotifications:
                settings.TelegramNotificationsEnabled = !settings.TelegramNotificationsEnabled;
                await EditScreenAsync(context, callback, SettingsScreen(context), ct);
                return settings.TelegramNotificationsEnabled ? context.Texts.SettingsOn : context.Texts.SettingsOff;

            case TelegramCallbacks.SettingsToggleOffset:
            {
                if (int.TryParse(arg1, out var minutes) && TelegramMenus.ReminderOffsets.Contains(minutes))
                {
                    var offsets = settings.TelegramReminderOffsetsMinutes.ToHashSet();
                    if (!offsets.Remove(minutes))
                    {
                        offsets.Add(minutes);
                    }

                    settings.TelegramReminderOffsetsMinutes = offsets.OrderByDescending(o => o).ToArray();
                }

                await EditScreenAsync(context, callback, SettingsScreen(context), ct);
                return null;
            }
        }

        // Everything below addresses one task.
        if (!TelegramCallbacks.TryParseTaskId(arg1, out var taskId))
        {
            return null;
        }

        var task = await LoadTaskAsync(taskId, ct);
        if (task is null)
        {
            await EditAsync(context, callback, context.Texts.TaskGone, context.Menus.BackToMenuOnly(), ct);
            return context.Texts.TaskGone;
        }

        switch (action)
        {
            case TelegramCallbacks.Task:
                await EditScreenAsync(context, callback, TaskScreen(context, task, null), ct);
                return null;

            case TelegramCallbacks.ToggleDone:
            {
                var wasDone = task.Status == TaskStatus.Done;
                task.Status = wasDone ? TaskStatus.InProgress : TaskStatus.Done;
                task.CompletedAt = wasDone ? null : DateTime.UtcNow;
                task.UpdatedAt = DateTime.UtcNow;

                await EditScreenAsync(context, callback, TaskScreen(context, task, null), ct);
                return wasDone ? context.Texts.SavedReopened : context.Texts.SavedDone;
            }

            case TelegramCallbacks.TogglePin:
                task.IsPinned = !task.IsPinned;
                task.UpdatedAt = DateTime.UtcNow;
                await EditScreenAsync(context, callback, TaskScreen(context, task, null), ct);
                return task.IsPinned ? context.Texts.SavedPinned : context.Texts.SavedUnpinned;

            case TelegramCallbacks.PriorityMenu:
                await EditAsync(context, callback,
                    context.Formatter.TaskCard(task, context.NowUtc), context.Menus.Priority(task), ct);
                return null;

            case TelegramCallbacks.PrioritySet:
            {
                if (int.TryParse(arg2, out var value) && Enum.IsDefined(typeof(TaskPriority), value))
                {
                    task.Priority = (TaskPriority)value;
                    task.UpdatedAt = DateTime.UtcNow;
                }

                await EditScreenAsync(context, callback, TaskScreen(context, task, null), ct);
                return context.Texts.SavedPriority;
            }

            case TelegramCallbacks.StatusMenu:
                await EditAsync(context, callback,
                    context.Formatter.TaskCard(task, context.NowUtc), context.Menus.Status(task), ct);
                return null;

            case TelegramCallbacks.StatusSet:
            {
                if (int.TryParse(arg2, out var value) && Enum.IsDefined(typeof(TaskStatus), value))
                {
                    var newStatus = (TaskStatus)value;
                    task.CompletedAt = newStatus == TaskStatus.Done
                        ? task.CompletedAt ?? DateTime.UtcNow
                        : null;
                    task.Status = newStatus;
                    task.UpdatedAt = DateTime.UtcNow;
                }

                await EditScreenAsync(context, callback, TaskScreen(context, task, null), ct);
                return context.Texts.SavedStatus;
            }

            case TelegramCallbacks.ScheduleMenu:
                await EditAsync(context, callback,
                    context.Formatter.TaskCard(task, context.NowUtc, context.Texts.SchedulePrompt),
                    context.Menus.Schedule(task.Id), ct);
                return null;

            case TelegramCallbacks.ScheduleSet:
            {
                if (arg2 == TelegramSchedule.Custom)
                {
                    StartPending(context.Settings, TelegramPending.EditDue, task.Id);
                    await EditAsync(context, callback, context.Texts.PromptCustomDue, context.Menus.CancelOnly(), ct);
                    return null;
                }

                var due = ResolveScheduleCode(context, arg2);
                await SetDueDateAsync(task, due, ct);
                await EditScreenAsync(context, callback, TaskScreen(context, task, null), ct);
                return due is null ? context.Texts.SavedCleared : context.Texts.SavedDue;
            }

            case TelegramCallbacks.EditMenu:
                await EditAsync(context, callback,
                    context.Formatter.TaskCard(task, context.NowUtc), context.Menus.Edit(task.Id), ct);
                return null;

            case TelegramCallbacks.EditTitle:
                StartPending(context.Settings, TelegramPending.EditTitle, task.Id);
                await EditAsync(context, callback, context.Texts.PromptEditTitle, context.Menus.CancelOnly(), ct);
                return null;

            case TelegramCallbacks.EditDescription:
                StartPending(context.Settings, TelegramPending.EditDescription, task.Id);
                await EditAsync(context, callback, context.Texts.PromptEditDescription, context.Menus.CancelOnly(), ct);
                return null;

            case TelegramCallbacks.DeleteMenu:
                await EditAsync(context, callback,
                    context.Formatter.TaskCard(task, context.NowUtc, context.Texts.DeleteConfirm),
                    context.Menus.DeleteConfirm(task.Id), ct);
                return null;

            case TelegramCallbacks.DeleteConfirm:
                _db.Tasks.Remove(task);
                await EditAsync(context, callback, context.Texts.Deleted, context.Menus.BackToMenuOnly(), ct);
                return context.Texts.Deleted;

            default:
                return null;
        }
    }

    // ------------------------------------------------------------------ screens

    private static Screen MenuScreen(BotContext context) =>
        new(context.Texts.MenuTitle, context.Menus.Main());

    private async Task<Screen> ListScreenAsync(BotContext context, string viewKey, int page, CancellationToken ct)
    {
        var tasks = await QueryViewAsync(context, viewKey, ct);
        var pageCount = Math.Max(1, (int)Math.Ceiling(tasks.Count / (double)TelegramViews.PageSize));
        page = Math.Clamp(page, 0, pageCount - 1);

        var pageItems = tasks.Skip(page * TelegramViews.PageSize).Take(TelegramViews.PageSize).ToList();
        var header = ViewTitle(context, viewKey);

        if (tasks.Count == 0)
        {
            return new Screen($"{header}\n\n{context.Texts.EmptyList}", context.Menus.BackToMenuOnly());
        }

        var body = string.Join("\n\n", pageItems.Select(t => context.Formatter.TaskLine(t, context.NowUtc)));
        var footer = string.Format(context.Texts.PageOf, page + 1, pageCount, tasks.Count);

        return new Screen($"{header}\n\n{body}\n\n<i>{footer}</i>",
            context.Menus.List(pageItems, viewKey, page, pageCount));
    }

    private async Task<Screen> TaskScreenAsync(BotContext context, Guid taskId, string? header, CancellationToken ct)
    {
        var task = await LoadTaskAsync(taskId, ct);
        return task is null
            ? new Screen(context.Texts.TaskGone, context.Menus.BackToMenuOnly())
            : TaskScreen(context, task, header);
    }

    private static Screen TaskScreen(BotContext context, TaskItem task, string? header) =>
        new(context.Formatter.TaskCard(task, context.NowUtc, header), context.Menus.Task(task));

    private static Screen SettingsScreen(BotContext context)
    {
        var settings = context.Settings;
        var texts = context.Texts;

        var offsets = settings.TelegramReminderOffsetsMinutes.Length == 0
            ? texts.OffsetNone
            : string.Join(", ", settings.TelegramReminderOffsetsMinutes
                .OrderByDescending(o => o)
                .Select(context.Menus.OffsetLabel));

        var body = $"{texts.SettingsTitle}\n\n"
                   + $"🔔 {texts.SettingsNotifications}: <b>"
                   + (settings.TelegramNotificationsEnabled ? texts.SettingsOn : texts.SettingsOff) + "</b>\n"
                   + $"⏰ {texts.SettingsOffsets}: {offsets}\n"
                   + $"🌍 {texts.SettingsTimeZone}: {TelegramFormatter.Escape(settings.TimeZoneId)}";

        return new Screen(body, context.Menus.Settings(settings));
    }

    private static string ViewTitle(BotContext context, string viewKey) => viewKey switch
    {
        TelegramViews.Today => context.Texts.TitleToday,
        TelegramViews.Upcoming => context.Texts.TitleUpcoming,
        TelegramViews.Overdue => context.Texts.TitleOverdue,
        TelegramViews.Pinned => context.Texts.TitlePinned,
        TelegramViews.Completed => context.Texts.TitleCompleted,
        TelegramViews.Search => $"{context.Texts.TitleSearch}: "
                                + $"<code>{TelegramFormatter.Escape(context.Settings.TelegramLastSearch)}</code>",
        _ => context.Texts.TitleAll
    };

    // ------------------------------------------------------------------ data

    /// <summary>
    /// Mirrors the filters the web client uses, with the day boundary taken from the
    /// stored time zone instead of a browser-supplied offset.
    /// </summary>
    private async Task<List<TaskItem>> QueryViewAsync(BotContext context, string viewKey, CancellationToken ct)
    {
        var query = _db.Tasks
            .AsNoTracking()
            .Include(t => t.TaskTags)
            .ThenInclude(tt => tt.Tag)
            .AsQueryable();

        var localNow = context.Formatter.LocalNow(context.NowUtc);
        var todayEndUtc = context.Formatter.ToUtc(localNow.Date.AddDays(1));
        var byDueDate = false;

        switch (viewKey)
        {
            case TelegramViews.Today:
                query = query.Where(t => t.Status != TaskStatus.Done && t.DueDate != null && t.DueDate < todayEndUtc);
                byDueDate = true;
                break;

            case TelegramViews.Upcoming:
                query = query.Where(t => t.Status != TaskStatus.Done && t.DueDate != null && t.DueDate >= todayEndUtc);
                byDueDate = true;
                break;

            case TelegramViews.Overdue:
                query = query.Where(t => t.Status != TaskStatus.Done && t.DueDate != null && t.DueDate < context.NowUtc);
                byDueDate = true;
                break;

            case TelegramViews.Pinned:
                query = query.Where(t => t.IsPinned);
                break;

            case TelegramViews.Completed:
                query = query.Where(t => t.Status == TaskStatus.Done).OrderByDescending(t => t.CompletedAt);
                return await query.Take(TelegramViews.PageSize * 10).ToListAsync(ct);

            case TelegramViews.Search:
            {
                var search = context.Settings.TelegramLastSearch;
                if (string.IsNullOrWhiteSpace(search))
                {
                    return new List<TaskItem>();
                }

                var pattern = "%" + search.Trim()
                    .Replace("\\", "\\\\")
                    .Replace("%", "\\%")
                    .Replace("_", "\\_") + "%";

                query = query.Where(t =>
                    EF.Functions.ILike(t.Title, pattern, "\\") ||
                    (t.Description != null && EF.Functions.ILike(t.Description, pattern, "\\")) ||
                    t.TaskTags.Any(tt => EF.Functions.ILike(tt.Tag.Name, pattern, "\\")));
                break;
            }
        }

        query = byDueDate
            ? query.OrderBy(t => t.DueDate).ThenByDescending(t => t.Priority)
            : query.OrderByDescending(t => t.IsPinned)
                   .ThenBy(t => t.SortOrder)
                   .ThenBy(t => t.DueDate)
                   .ThenByDescending(t => t.Priority);

        return await query.Take(TelegramViews.PageSize * 10).ToListAsync(ct);
    }

    private Task<TaskItem?> LoadTaskAsync(Guid id, CancellationToken ct) =>
        _db.Tasks
            .Include(t => t.TaskTags)
            .ThenInclude(tt => tt.Tag)
            .FirstOrDefaultAsync(t => t.Id == id, ct);

    private async Task<TaskItem> CreateTaskAsync(string title, CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        // New cards land on top of the To-do column, same as the web client.
        var minOrder = await _db.Tasks
            .Where(t => t.Status == TaskStatus.Todo)
            .Select(t => (double?)t.SortOrder)
            .MinAsync(ct) ?? 0d;

        var task = new TaskItem
        {
            Title = Truncate(title, 300),
            SortOrder = minOrder - 1d,
            CreatedAt = now,
            UpdatedAt = now
        };

        _db.Tasks.Add(task);
        await _db.SaveChangesAsync(ct);
        return task;
    }

    /// <summary>
    /// Moving a due date invalidates the reminders already sent for the old one,
    /// otherwise the new time would be skipped as "already notified".
    /// </summary>
    private async Task SetDueDateAsync(TaskItem task, DateTime? dueUtc, CancellationToken ct)
    {
        if (task.DueDate == dueUtc)
        {
            return;
        }

        task.DueDate = dueUtc;
        task.UpdatedAt = DateTime.UtcNow;

        var stale = await _db.TaskReminders.Where(r => r.TaskId == task.Id).ToListAsync(ct);
        _db.TaskReminders.RemoveRange(stale);
    }

    private static DateTime? ResolveScheduleCode(BotContext context, string? code)
    {
        var formatter = context.Formatter;
        var localNow = formatter.LocalNow(context.NowUtc);

        // Trimmed to whole minutes so the card never reads "in 14 min" right after "+15 min".
        var fromNow = new DateTime(localNow.Year, localNow.Month, localNow.Day,
            localNow.Hour, localNow.Minute, 0);

        return code switch
        {
            TelegramSchedule.Plus15 => formatter.ToUtc(fromNow.AddMinutes(15)),
            TelegramSchedule.Plus30 => formatter.ToUtc(fromNow.AddMinutes(30)),
            TelegramSchedule.Plus1Hour => formatter.ToUtc(fromNow.AddHours(1)),
            TelegramSchedule.Plus3Hours => formatter.ToUtc(fromNow.AddHours(3)),
            TelegramSchedule.TodayEvening => formatter.ToUtc(NextSlot(localNow, 0, 18)),
            TelegramSchedule.TomorrowMorning => formatter.ToUtc(localNow.Date.AddDays(1).AddHours(9)),
            TelegramSchedule.TomorrowEvening => formatter.ToUtc(localNow.Date.AddDays(1).AddHours(18)),
            TelegramSchedule.NextWeek => formatter.ToUtc(fromNow.AddDays(7)),
            _ => null
        };
    }

    /// <summary>"Today 18:00" has to roll over to tomorrow once 18:00 has passed.</summary>
    private static DateTime NextSlot(DateTime localNow, int dayOffset, int hour)
    {
        var slot = localNow.Date.AddDays(dayOffset).AddHours(hour);
        return slot <= localNow ? slot.AddDays(1) : slot;
    }

    // ------------------------------------------------------------------ plumbing

    private static void StartPending(UserSettings settings, string action, Guid? taskId)
    {
        settings.TelegramPendingAction = action;
        settings.TelegramPendingTaskId = taskId;
    }

    private static void ClearPending(UserSettings settings)
    {
        settings.TelegramPendingAction = null;
        settings.TelegramPendingTaskId = null;
    }

    private static string Truncate(string value, int limit)
    {
        var trimmed = value.Trim();
        return trimmed.Length <= limit ? trimmed : trimmed[..limit];
    }

    private Task SendScreenAsync(BotContext context, Screen screen, CancellationToken ct) =>
        SendAsync(context, screen.Text, screen.Keyboard, ct);

    private async Task SendAsync(BotContext context, string text, InlineKeyboard? keyboard, CancellationToken ct) =>
        await _client.SendMessageAsync(context.Token, context.ChatId, text, keyboard, ct);

    private Task EditScreenAsync(BotContext context, TelegramCallbackQuery callback, Screen screen, CancellationToken ct) =>
        EditAsync(context, callback, screen.Text, screen.Keyboard, ct);

    private async Task EditAsync(
        BotContext context, TelegramCallbackQuery callback, string text, InlineKeyboard? keyboard, CancellationToken ct)
    {
        var edited = await _client.EditMessageAsync(
            context.Token, context.ChatId, callback.MessageId, text, keyboard, ct);

        if (!edited)
        {
            // The original message may be too old for Telegram to edit; post a fresh one.
            await _client.SendMessageAsync(context.Token, context.ChatId, text, keyboard, ct);
        }
    }
}
