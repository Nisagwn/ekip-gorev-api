using EkipGorevApi.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EkipGorevApi.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<TaskItem> Tasks => Set<TaskItem>();
    public DbSet<StatusChange> StatusChanges => Set<StatusChange>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configuration)
    {
        configuration.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
        configuration.Properties<TaskItemStatus>().HaveConversion<string>().HaveMaxLength(20);
        configuration.Properties<TaskPriority>().HaveConversion<string>().HaveMaxLength(20);
        configuration.Properties<UserRole>().HaveConversion<string>().HaveMaxLength(20);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(user =>
        {
            user.Property(u => u.Name).HasMaxLength(100);
            user.HasData(
                new User { Id = 1, Name = "Ayşe", Role = UserRole.Manager },
                new User { Id = 2, Name = "Mehmet", Role = UserRole.Member },
                new User { Id = 3, Name = "Zeynep", Role = UserRole.Member },
                new User { Id = 4, Name = "Can", Role = UserRole.Member });
        });

        modelBuilder.Entity<TaskItem>(task =>
        {
            task.Property(t => t.Title).HasMaxLength(200);
            task.HasOne(t => t.Assignee).WithMany().HasForeignKey(t => t.AssigneeId).OnDelete(DeleteBehavior.Restrict);
            task.HasMany(t => t.SubTasks).WithOne().HasForeignKey(s => s.TaskItemId);
            task.HasMany(t => t.StatusChanges).WithOne().HasForeignKey(c => c.TaskItemId);

            // Raporun açık/geciken bölümü, durum filtresi ve aktif görev sınırı bu indeksi kullanır.
            task.HasIndex(t => new { t.Status, t.AssigneeId, t.DueDate });
            // Raporun "son 30 günde tamamlananlar" bölümü bu indeksi kullanır.
            task.HasIndex(t => new { t.CompletedAt, t.AssigneeId, t.StartedAt });
        });

        modelBuilder.Entity<SubTask>().ToTable("SubTasks").Property(s => s.Title).HasMaxLength(200);

        modelBuilder.Entity<StatusChange>()
            .HasOne(c => c.ChangedByUser).WithMany().HasForeignKey(c => c.ChangedByUserId).OnDelete(DeleteBehavior.Restrict);
    }

    /// <summary>SQLite tarihin UTC olduğunu saklamaz; okurken işaretlenmezse JSON'da "Z" eki kaybolur.</summary>
    private class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
        value => value,
        value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
}
