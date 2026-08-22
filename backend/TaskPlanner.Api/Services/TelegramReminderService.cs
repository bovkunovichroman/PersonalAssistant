using Microsoft.EntityFrameworkCore;
using TaskPlanner.Api.Data;
using TaskPlanner.Api.Models;
using TaskStatus = TaskPlanner.Api.Models.TaskStatus;

namespace TaskPlanner.Api.Services;

/// <summary>
/// Single background loop that (a) completes the Telegram chat-linking handshake by
/// polling getUpdates for a pending link code, and (b) scans open tasks for due-date
/// reminder offsets that just crossed their threshold and sends them.
/// </summary>
public class TelegramReminderService : BackgroundService
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(30);

    // Reminders only look this far into the past so enabling the feature doesn't
    // suddenly fire for tasks that have been overdue for weeks.
    private static readonly TimeSpan MaxOverdueWindow = TimeSpan.FromHours(24);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<TelegramReminderService> _logger;

    public TelegramReminderService(IServiceScopeFactory scopeFactory, ILogger<TelegramReminderService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(PollInterval);

        do
        {
            try
            {
                await TickAsync(stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogError(ex, "Telegram reminder tick failed.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task TickAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PlannerDbContext>();
        var telegram = scope.ServiceProvider.GetRequiredService<ITelegramClient>();

        var settings = await db.UserSettings.FirstOrDefaultAsync(ct);
        if (settings is null || string.IsNullOrWhiteSpace(settings.TelegramBotToken))
        {
            return;
        }

        var dirty = await ProcessUpdatesAsync(db, telegram, settings, ct);
        dirty |= await SendDueRemindersAsync(db, telegram, settings, ct);

        if (dirty)
        {
            await db.SaveChangesAsync(ct);
        }
    }

    /// <summary>Advances the update offset and completes a pending link code if one of the new messages matches it.</summary>
    private async Task<bool> ProcessUpdatesAsync(PlannerDbContext db, ITelegramClient telegram, UserSettings settings, CancellationToken ct)
    {
        var updates = await telegram.GetUpdatesAsync(settings.TelegramBotToken!, settings.TelegramLastUpdateId + 1, ct);
        if (updates.Count == 0)
        {
            return false;
        }

        var codePending = !string.IsNullOrEmpty(settings.TelegramLinkCode)
                           && settings.TelegramLinkCodeExpiresAt > DateTime.UtcNow;

        foreach (var update in updates)
        {
            settings.TelegramLastUpdateId = Math.Max(settings.TelegramLastUpdateId, update.UpdateId);

            if (!codePending || string.IsNullOrWhiteSpace(update.Text))
            {
                continue;
            }

            var text = update.Text.Trim().TrimStart('/');
            var matches = text.Equals(settings.TelegramLinkCode, StringComparison.OrdinalIgnoreCase)
                          || text.Equals($"start {settings.TelegramLinkCode}", StringComparison.OrdinalIgnoreCase);

            if (!matches)
            {
                continue;
            }

            settings.TelegramChatId = update.ChatId;
            settings.TelegramLinkCode = null;
            settings.TelegramLinkCodeExpiresAt = null;
            codePending = false;

            var welcome = settings.Language == "en"
                ? "✅ Connected! Task Planner will send task reminders here."
                : "✅ Готово! Task Planner будет присылать сюда напоминания о задачах.";
            await telegram.SendMessageAsync(settings.TelegramBotToken!, update.ChatId, welcome, ct);
        }

        return true;
    }

    private async Task<bool> SendDueRemindersAsync(PlannerDbContext db, ITelegramClient telegram, UserSettings settings, CancellationToken ct)
    {
        if (!settings.TelegramNotificationsEnabled || string.IsNullOrEmpty(settings.TelegramChatId))
        {
            return false;
        }

        var offsets = settings.TelegramReminderOffsetsMinutes.Distinct().ToList();
        if (offsets.Count == 0)
        {
            return false;
        }

        var now = DateTime.UtcNow;
        var horizon = now.AddMinutes(offsets.Max());
        var earliestDue = now - MaxOverdueWindow;

        var candidates = await db.Tasks
            .AsNoTracking()
            .Include(t => t.TaskTags).ThenInclude(tt => tt.Tag)
            .Where(t => t.Status != TaskStatus.Done
                        && t.DueDate != null
                        && t.DueDate >= earliestDue
                        && t.DueDate <= horizon)
            .ToListAsync(ct);

        if (candidates.Count == 0)
        {
            return false;
        }

        var taskIds = candidates.Select(t => t.Id).ToList();
        var sentSet = (await db.TaskReminders
                .Where(r => taskIds.Contains(r.TaskId))
                .Select(r => new { r.TaskId, r.OffsetMinutes })
                .ToListAsync(ct))
            .Select(r => (r.TaskId, r.OffsetMinutes))
            .ToHashSet();

        var dirty = false;

        foreach (var task in candidates)
        {
            foreach (var offset in offsets)
            {
                if (sentSet.Contains((task.Id, offset)))
                {
                    continue;
                }

                var fireAt = task.DueDate!.Value.AddMinutes(-offset);
                if (fireAt > now)
                {
                    continue;
                }

                var text = BuildReminderText(task, offset, settings.Language);
                var sent = await telegram.SendMessageAsync(settings.TelegramBotToken!, settings.TelegramChatId!, text, ct);
                if (sent)
                {
                    db.TaskReminders.Add(new TaskReminder { TaskId = task.Id, OffsetMinutes = offset });
                    dirty = true;
                }
            }
        }

        return dirty;
    }

    private static string BuildReminderText(TaskItem task, int offsetMinutes, string language)
    {
        var isEn = language == "en";
        var icon = offsetMinutes == 0 ? "🔔" : "⏰";
        var title = Escape(task.Title);

        var whenLine = offsetMinutes == 0
            ? (isEn ? "Due now" : "Пора выполнять")
            : (isEn ? $"Due in {offsetMinutes} min" : $"Через {offsetMinutes} мин.");

        var tags = task.TaskTags.Where(tt => tt.Tag is not null).Select(tt => tt.Tag.Name).ToList();
        var tagsLine = tags.Count > 0 ? $"\n🏷 {Escape(string.Join(", ", tags))}" : "";

        return $"{icon} <b>{title}</b>\n{whenLine}{tagsLine}";
    }

    private static string Escape(string value) =>
        value.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
}
