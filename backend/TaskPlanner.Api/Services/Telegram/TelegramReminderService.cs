using Microsoft.EntityFrameworkCore;
using TaskPlanner.Api.Data;
using TaskPlanner.Api.Models;
using TaskStatus = TaskPlanner.Api.Models.TaskStatus;

namespace TaskPlanner.Api.Services.Telegram;

/// <summary>
/// Scans open tasks for due-date reminder offsets that just crossed their threshold
/// and sends the full task card, with buttons to finish or postpone it on the spot.
/// Incoming messages are the job of <see cref="TelegramBotService"/>.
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

        var settings = await db.UserSettings.AsNoTracking().FirstOrDefaultAsync(ct);
        if (settings is null
            || string.IsNullOrWhiteSpace(settings.TelegramBotToken)
            || string.IsNullOrEmpty(settings.TelegramChatId)
            || !settings.TelegramNotificationsEnabled)
        {
            return;
        }

        var offsets = settings.TelegramReminderOffsetsMinutes.Distinct().ToList();
        if (offsets.Count == 0)
        {
            return;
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
            return;
        }

        var taskIds = candidates.Select(t => t.Id).ToList();
        var sentSet = (await db.TaskReminders
                .Where(r => taskIds.Contains(r.TaskId))
                .Select(r => new { r.TaskId, r.OffsetMinutes })
                .ToListAsync(ct))
            .Select(r => (r.TaskId, r.OffsetMinutes))
            .ToHashSet();

        var texts = TelegramTexts.For(settings.Language);
        var formatter = new TelegramFormatter(texts, TelegramFormatter.ResolveZone(settings.TimeZoneId));
        var menus = new TelegramMenus(texts, formatter);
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

                var header = offset == 0
                    ? texts.ReminderDueNow
                    : string.Format(texts.ReminderInMinutes, offset);

                var sent = await telegram.SendMessageAsync(
                    settings.TelegramBotToken!,
                    settings.TelegramChatId!,
                    formatter.TaskCard(task, now, header),
                    menus.Reminder(task),
                    ct);

                if (sent is not null)
                {
                    db.TaskReminders.Add(new TaskReminder { TaskId = task.Id, OffsetMinutes = offset });
                    dirty = true;
                }
            }
        }

        if (dirty)
        {
            await db.SaveChangesAsync(ct);
        }
    }
}
