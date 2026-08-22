using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;
using TaskPlanner.Api.Data;

#nullable disable

namespace TaskPlanner.Api.Data.Migrations;

[DbContext(typeof(PlannerDbContext))]
partial class PlannerDbContextModelSnapshot : ModelSnapshot
{
    protected override void BuildModel(ModelBuilder modelBuilder)
    {
        modelBuilder
            .HasAnnotation("ProductVersion", "8.0.8")
            .HasAnnotation("Relational:MaxIdentifierLength", 63);

        NpgsqlModelBuilderExtensions.UseIdentityByDefaultColumns(modelBuilder);

        modelBuilder.Entity("TaskPlanner.Api.Models.Tag", b =>
        {
            b.Property<Guid>("Id")
                .ValueGeneratedOnAdd()
                .HasColumnType("uuid");

            b.Property<string>("ColorHex")
                .IsRequired()
                .HasMaxLength(9)
                .HasColumnType("character varying(9)");

            b.Property<DateTime>("CreatedAt")
                .HasColumnType("timestamp with time zone");

            b.Property<string>("Name")
                .IsRequired()
                .HasMaxLength(60)
                .HasColumnType("character varying(60)");

            b.HasKey("Id");

            b.HasIndex("Name")
                .IsUnique();

            b.ToTable("Tags");
        });

        modelBuilder.Entity("TaskPlanner.Api.Models.TaskItem", b =>
        {
            b.Property<Guid>("Id")
                .ValueGeneratedOnAdd()
                .HasColumnType("uuid");

            b.Property<DateTime?>("CompletedAt")
                .HasColumnType("timestamp with time zone");

            b.Property<DateTime>("CreatedAt")
                .HasColumnType("timestamp with time zone");

            b.Property<string>("Description")
                .HasMaxLength(20000)
                .HasColumnType("character varying(20000)");

            b.Property<DateTime?>("DueDate")
                .HasColumnType("timestamp with time zone");

            b.Property<bool>("IsPinned")
                .HasColumnType("boolean");

            b.Property<int>("Priority")
                .HasColumnType("integer");

            b.Property<double>("SortOrder")
                .HasColumnType("double precision");

            b.Property<int>("Status")
                .HasColumnType("integer");

            b.Property<string>("Title")
                .IsRequired()
                .HasMaxLength(300)
                .HasColumnType("character varying(300)");

            b.Property<DateTime>("UpdatedAt")
                .HasColumnType("timestamp with time zone");

            b.HasKey("Id");

            b.HasIndex("DueDate");

            b.HasIndex("IsPinned");

            b.HasIndex("Status");

            b.ToTable("Tasks");
        });

        modelBuilder.Entity("TaskPlanner.Api.Models.TaskTag", b =>
        {
            b.Property<Guid>("TaskId")
                .HasColumnType("uuid");

            b.Property<Guid>("TagId")
                .HasColumnType("uuid");

            b.HasKey("TaskId", "TagId");

            b.HasIndex("TagId");

            b.ToTable("TaskTags");
        });

        modelBuilder.Entity("TaskPlanner.Api.Models.TaskReminder", b =>
        {
            b.Property<Guid>("Id")
                .ValueGeneratedOnAdd()
                .HasColumnType("uuid");

            b.Property<int>("OffsetMinutes")
                .HasColumnType("integer");

            b.Property<DateTime>("SentAt")
                .HasColumnType("timestamp with time zone");

            b.Property<Guid>("TaskId")
                .HasColumnType("uuid");

            b.HasKey("Id");

            b.HasIndex("TaskId", "OffsetMinutes")
                .IsUnique();

            b.ToTable("TaskReminders");
        });

        modelBuilder.Entity("TaskPlanner.Api.Models.UserSettings", b =>
        {
            b.Property<Guid>("Id")
                .ValueGeneratedOnAdd()
                .HasColumnType("uuid");

            b.Property<int>("AutoLockMinutes")
                .HasColumnType("integer");

            b.Property<DateTime>("CreatedAt")
                .HasColumnType("timestamp with time zone");

            b.Property<string>("Language")
                .IsRequired()
                .HasMaxLength(5)
                .HasColumnType("character varying(5)");

            b.Property<string>("PinHash")
                .IsRequired()
                .HasMaxLength(200)
                .HasColumnType("character varying(200)");

            b.Property<string>("TelegramBotToken")
                .HasMaxLength(200)
                .HasColumnType("character varying(200)");

            b.Property<string>("TelegramBotUsername")
                .HasMaxLength(100)
                .HasColumnType("character varying(100)");

            b.Property<string>("TelegramChatId")
                .HasMaxLength(50)
                .HasColumnType("character varying(50)");

            b.Property<string>("TelegramLastSearch")
                .HasMaxLength(100)
                .HasColumnType("character varying(100)");

            b.Property<int>("TelegramLastUpdateId")
                .HasColumnType("integer");

            b.Property<string>("TelegramLinkCode")
                .HasMaxLength(10)
                .HasColumnType("character varying(10)");

            b.Property<DateTime?>("TelegramLinkCodeExpiresAt")
                .HasColumnType("timestamp with time zone");

            b.Property<bool>("TelegramNotificationsEnabled")
                .HasColumnType("boolean");

            b.Property<string>("TelegramPendingAction")
                .HasMaxLength(40)
                .HasColumnType("character varying(40)");

            b.Property<Guid?>("TelegramPendingTaskId")
                .HasColumnType("uuid");

            b.Property<int[]>("TelegramReminderOffsetsMinutes")
                .IsRequired()
                .HasColumnType("integer[]")
                .HasDefaultValueSql("ARRAY[15,30,5,0]::integer[]");

            b.Property<string>("Theme")
                .IsRequired()
                .HasMaxLength(10)
                .HasColumnType("character varying(10)");

            b.Property<string>("TimeZoneId")
                .IsRequired()
                .HasMaxLength(64)
                .HasColumnType("character varying(64)")
                .HasDefaultValue("UTC");

            b.Property<DateTime>("UpdatedAt")
                .HasColumnType("timestamp with time zone");

            b.HasKey("Id");

            b.ToTable("UserSettings");
        });

        modelBuilder.Entity("TaskPlanner.Api.Models.TaskTag", b =>
        {
            b.HasOne("TaskPlanner.Api.Models.Tag", "Tag")
                .WithMany("TaskTags")
                .HasForeignKey("TagId")
                .OnDelete(DeleteBehavior.Cascade)
                .IsRequired();

            b.HasOne("TaskPlanner.Api.Models.TaskItem", "Task")
                .WithMany("TaskTags")
                .HasForeignKey("TaskId")
                .OnDelete(DeleteBehavior.Cascade)
                .IsRequired();

            b.Navigation("Tag");

            b.Navigation("Task");
        });

        modelBuilder.Entity("TaskPlanner.Api.Models.TaskReminder", b =>
        {
            b.HasOne("TaskPlanner.Api.Models.TaskItem", "Task")
                .WithMany()
                .HasForeignKey("TaskId")
                .OnDelete(DeleteBehavior.Cascade)
                .IsRequired();

            b.Navigation("Task");
        });

        modelBuilder.Entity("TaskPlanner.Api.Models.Tag", b =>
        {
            b.Navigation("TaskTags");
        });

        modelBuilder.Entity("TaskPlanner.Api.Models.TaskItem", b =>
        {
            b.Navigation("TaskTags");
        });
    }
}
