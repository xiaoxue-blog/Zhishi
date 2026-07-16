using Microsoft.EntityFrameworkCore;
using Zhishi.Core.Models;

namespace Zhishi.Data;

public class ZhishiDbContext : DbContext
{
    public DbSet<CalendarEvent> Events => Set<CalendarEvent>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Tag> Tags => Set<Tag>();
    public DbSet<Reminder> Reminders => Set<Reminder>();
    public DbSet<EventCategory> EventCategories => Set<EventCategory>();

    public ZhishiDbContext(DbContextOptions<ZhishiDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<CalendarEvent>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Title).IsRequired().HasMaxLength(500);
            entity.Property(e => e.Description).HasMaxLength(5000);
            entity.Property(e => e.Location).HasMaxLength(500);
            entity.Property(e => e.Color).HasMaxLength(20);
            entity.Property(e => e.RecurrenceRule).HasMaxLength(1000);

            entity.HasOne(e => e.Category)
                .WithMany(c => c.Events)
                .HasForeignKey(e => e.CategoryId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.ParentEvent)
                .WithMany()
                .HasForeignKey(e => e.ParentEventId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasMany(e => e.Tags)
                .WithMany(t => t.Events)
                .UsingEntity(j => j.ToTable("EventTags"));

            entity.HasMany(e => e.Reminders)
                .WithOne(r => r.Event)
                .HasForeignKey(r => r.EventId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Category>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Color).IsRequired().HasMaxLength(20);
            entity.HasIndex(e => e.Name).IsUnique();
        });

        modelBuilder.Entity<Tag>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
            entity.HasIndex(e => e.Name).IsUnique();
        });

        modelBuilder.Entity<Reminder>(entity =>
        {
            entity.HasKey(e => e.Id);
        });

        // Seed default categories
        modelBuilder.Entity<Category>().HasData(
            new Category { Id = 1, Name = "工作", Color = "#4A90D9" },
            new Category { Id = 2, Name = "个人", Color = "#7ED321" },
            new Category { Id = 3, Name = "重要", Color = "#D0021B" },
            new Category { Id = 4, Name = "学习", Color = "#F5A623" }
        );

        modelBuilder.Entity<EventCategory>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(7);
            entity.Property(e => e.Color).IsRequired().HasMaxLength(20);
            entity.HasIndex(e => e.Name).IsUnique();
        });

        // Seed default event categories (countdown/anniversary)
        modelBuilder.Entity<EventCategory>().HasData(
            new EventCategory { Id = 1, Name = "生日", Color = "#FF2D55", IsDefault = true, SortOrder = 0 },
            new EventCategory { Id = 2, Name = "相识", Color = "#FF9500", IsDefault = true, SortOrder = 1 },
            new EventCategory { Id = 3, Name = "友谊", Color = "#34C759", IsDefault = true, SortOrder = 2 },
            new EventCategory { Id = 4, Name = "偶像", Color = "#AF52DE", IsDefault = true, SortOrder = 3 },
            new EventCategory { Id = 5, Name = "工作", Color = "#007AFF", IsDefault = true, SortOrder = 4 },
            new EventCategory { Id = 6, Name = "其他", Color = "#8E8E93", IsDefault = true, SortOrder = 5 }
        );
    }
}
