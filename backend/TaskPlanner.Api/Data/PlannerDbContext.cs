using Microsoft.EntityFrameworkCore;
using TaskPlanner.Api.Models;

namespace TaskPlanner.Api.Data;

public class PlannerDbContext : DbContext
{
    public PlannerDbContext(DbContextOptions<PlannerDbContext> options) : base(options)
    {
    }

    public DbSet<TaskItem> Tasks => Set<TaskItem>();
    public DbSet<Tag> Tags => Set<Tag>();
    public DbSet<TaskTag> TaskTags => Set<TaskTag>();
    public DbSet<UserSettings> UserSettings => Set<UserSettings>();
    public DbSet<TaskReminder> TaskReminders => Set<TaskReminder>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<TaskItem>(entity =>
        {
            entity.HasKey(t => t.Id);
            entity.Property(t => t.Title).IsRequired().HasMaxLength(300);
            entity.Property(t => t.Description).HasMaxLength(20000);
            entity.HasIndex(t => t.Status);
            entity.HasIndex(t => t.DueDate);
            entity.HasIndex(t => t.IsPinned);
        });

        modelBuilder.Entity<Tag>(entity =>
        {
            entity.HasKey(t => t.Id);
            entity.Property(t => t.Name).IsRequired().HasMaxLength(60);
            entity.Property(t => t.ColorHex).IsRequired().HasMaxLength(9);
            entity.HasIndex(t => t.Name).IsUnique();
        });

        modelBuilder.Entity<TaskTag>(entity =>
        {
            entity.HasKey(tt => new { tt.TaskId, tt.TagId });

            entity.HasOne(tt => tt.Task)
                  .WithMany(t => t.TaskTags)
                  .HasForeignKey(tt => tt.TaskId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(tt => tt.Tag)
                  .WithMany(t => t.TaskTags)
                  .HasForeignKey(tt => tt.TagId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<UserSettings>(entity =>
        {
            entity.HasKey(s => s.Id);
            entity.Property(s => s.PinHash).IsRequired().HasMaxLength(200);
            entity.Property(s => s.Language).IsRequired().HasMaxLength(5);
            entity.Property(s => s.Theme).IsRequired().HasMaxLength(10);
            entity.Property(s => s.TimeZoneId).IsRequired().HasMaxLength(64).HasDefaultValue("UTC");
            entity.Property(s => s.TelegramBotToken).HasMaxLength(200);
            entity.Property(s => s.TelegramBotUsername).HasMaxLength(100);
            entity.Property(s => s.TelegramChatId).HasMaxLength(50);
            entity.Property(s => s.TelegramLinkCode).HasMaxLength(10);
            entity.Property(s => s.TelegramPendingAction).HasMaxLength(40);
            entity.Property(s => s.TelegramLastSearch).HasMaxLength(100);
            entity.Property(s => s.TelegramReminderOffsetsMinutes)
                  .IsRequired()
                  .HasDefaultValueSql("ARRAY[15,30,5,0]::integer[]");
        });

        modelBuilder.Entity<TaskReminder>(entity =>
        {
            entity.HasKey(r => r.Id);

            entity.HasOne(r => r.Task)
                  .WithMany()
                  .HasForeignKey(r => r.TaskId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(r => new { r.TaskId, r.OffsetMinutes }).IsUnique();
        });
    }
}
