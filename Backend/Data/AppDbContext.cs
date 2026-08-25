using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Backend.Modules.ActivityLog;
using Backend.Modules.Auth;
using Backend.Modules.CustomTable;
using Backend.Modules.Notifications;
using Backend.Modules.RoutineWorkLog;
using Backend.Modules.Tasks;
using Backend.Modules.TaskNotes;
using Backend.Modules.Tags;
using Backend.Modules.Reports;

namespace Backend.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<TaskItem> Tasks => Set<TaskItem>();
    public DbSet<Status> Statuses => Set<Status>();
    public DbSet<CustomColumn> CustomColumns => Set<CustomColumn>();
    public DbSet<CustomRow> CustomRows => Set<CustomRow>();
    public DbSet<CustomCell> CustomCells => Set<CustomCell>();
    public DbSet<RoutineWorkLog> RoutineWorkLogs => Set<RoutineWorkLog>();
    public DbSet<UserPhoneNumber> UserPhoneNumbers => Set<UserPhoneNumber>();
    public DbSet<UserContactEmail> UserContactEmails => Set<UserContactEmail>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<TaskResolution> TaskResolutions => Set<TaskResolution>();
    public DbSet<RoutineWorkLogResolution> RoutineWorkLogResolutions => Set<RoutineWorkLogResolution>();
    public DbSet<TaskNote> TaskNotes => Set<TaskNote>();
    public DbSet<TaskNoteAttachment> TaskNoteAttachments => Set<TaskNoteAttachment>();
    public DbSet<TaskGeneralNote> TaskGeneralNotes => Set<TaskGeneralNote>();
    public DbSet<TaskGeneralNoteAttachment> TaskGeneralNoteAttachments => Set<TaskGeneralNoteAttachment>();
    public DbSet<Tag> Tags => Set<Tag>();
    public DbSet<TaskReport> TaskReports => Set<TaskReport>();
    public DbSet<ActivityLog> ActivityLogs => Set<ActivityLog>();
    public DbSet<TaskEditorGrant> TaskEditorGrants => Set<TaskEditorGrant>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>()
            .HasIndex(u => u.Email)
            .IsUnique();

        modelBuilder.Entity<TaskItem>()
            .HasOne(t => t.Status)
            .WithMany()
            .HasForeignKey(t => t.StatusId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<TaskItem>()
            .HasMany(t => t.Assignees)
            .WithMany()
            .UsingEntity(j => j.ToTable("TaskAssignees"));

        modelBuilder.Entity<TaskItem>()
            .HasMany(t => t.Editors)
            .WithMany()
            .UsingEntity(j => j.ToTable("TaskEditors"));

        modelBuilder.Entity<TaskEditorGrant>()
            .HasOne(g => g.TaskItem)
            .WithMany(t => t.EditorGrants)
            .HasForeignKey(g => g.TaskItemId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<TaskEditorGrant>()
            .HasOne(g => g.User)
            .WithMany()
            .HasForeignKey(g => g.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<TaskEditorGrant>()
            .HasIndex(g => new { g.TaskItemId, g.UserId })
            .IsUnique();

        modelBuilder.Entity<TaskItem>()
            .HasOne(t => t.CreatedBy)
            .WithMany()
            .HasForeignKey(t => t.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<TaskItem>()
            .HasOne(t => t.ParentTask)
            .WithMany(t => t.SubTasks)
            .HasForeignKey(t => t.ParentTaskId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<TaskItem>()
            .HasOne(t => t.Requester)
            .WithMany()
            .HasForeignKey(t => t.RequesterUserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<TaskItem>()
            .HasOne(t => t.DeletedBy)
            .WithMany()
            .HasForeignKey(t => t.DeletedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<TaskItem>()
            .HasOne(t => t.ResolvedBy)
            .WithMany()
            .HasForeignKey(t => t.ResolvedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<TaskItem>()
            .HasOne(t => t.ReopenedBy)
            .WithMany()
            .HasForeignKey(t => t.ReopenedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<RoutineWorkLog>()
            .HasOne(w => w.TaskItem)
            .WithMany()
            .HasForeignKey(w => w.TaskItemId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<RoutineWorkLog>()
            .HasOne(w => w.CreatedBy)
            .WithMany()
            .HasForeignKey(w => w.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<RoutineWorkLog>()
            .HasOne(w => w.ResolvedBy)
            .WithMany()
            .HasForeignKey(w => w.ResolvedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<RoutineWorkLog>()
            .HasOne(w => w.DeletedBy)
            .WithMany()
            .HasForeignKey(w => w.DeletedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<RoutineWorkLog>()
            .HasOne(w => w.ReopenedBy)
            .WithMany()
            .HasForeignKey(w => w.ReopenedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<RoutineWorkLog>()
            .HasMany(w => w.Assignees)
            .WithMany()
            .UsingEntity(j => j.ToTable("RoutineWorkLogAssignees"));

        modelBuilder.Entity<TaskResolution>()
            .HasIndex(r => new { r.TaskItemId, r.UserId })
            .IsUnique();

        modelBuilder.Entity<TaskResolution>()
            .HasOne(r => r.TaskItem)
            .WithMany(t => t.Resolutions)
            .HasForeignKey(r => r.TaskItemId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<TaskResolution>()
            .HasOne(r => r.User)
            .WithMany()
            .HasForeignKey(r => r.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<RoutineWorkLogResolution>()
            .HasIndex(r => new { r.RoutineWorkLogId, r.UserId })
            .IsUnique();

        modelBuilder.Entity<RoutineWorkLogResolution>()
            .HasOne(r => r.RoutineWorkLog)
            .WithMany(w => w.Resolutions)
            .HasForeignKey(r => r.RoutineWorkLogId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<RoutineWorkLogResolution>()
            .HasOne(r => r.User)
            .WithMany()
            .HasForeignKey(r => r.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<TaskNote>()
            .HasOne(n => n.RoutineWorkLog)
            .WithMany(w => w.Notes)
            .HasForeignKey(n => n.RoutineWorkLogId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<TaskNote>()
            .HasOne(n => n.CreatedBy)
            .WithMany()
            .HasForeignKey(n => n.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<TaskNote>()
            .HasOne(n => n.DeletedBy)
            .WithMany()
            .HasForeignKey(n => n.DeletedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<TaskNoteAttachment>()
            .HasOne(a => a.TaskNote)
            .WithMany(n => n.Attachments)
            .HasForeignKey(a => a.TaskNoteId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<TaskNoteAttachment>()
            .HasOne(a => a.UploadedBy)
            .WithMany()
            .HasForeignKey(a => a.UploadedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<TaskGeneralNote>()
            .HasOne(n => n.TaskItem)
            .WithMany()
            .HasForeignKey(n => n.TaskItemId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<TaskGeneralNote>()
            .HasOne(n => n.CreatedBy)
            .WithMany()
            .HasForeignKey(n => n.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<TaskGeneralNote>()
            .HasOne(n => n.DeletedBy)
            .WithMany()
            .HasForeignKey(n => n.DeletedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<TaskGeneralNoteAttachment>()
            .HasOne(a => a.TaskGeneralNote)
            .WithMany(n => n.Attachments)
            .HasForeignKey(a => a.TaskGeneralNoteId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<TaskGeneralNoteAttachment>()
            .HasOne(a => a.UploadedBy)
            .WithMany()
            .HasForeignKey(a => a.UploadedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<UserPhoneNumber>()
            .HasOne(p => p.User)
            .WithMany(u => u.PhoneNumbers)
            .HasForeignKey(p => p.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<UserContactEmail>()
            .HasOne(e => e.User)
            .WithMany(u => u.ContactEmails)
            .HasForeignKey(e => e.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Notification>()
            .HasOne(n => n.User)
            .WithMany()
            .HasForeignKey(n => n.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Notification>()
            .HasOne(n => n.RelatedTask)
            .WithMany()
            .HasForeignKey(n => n.RelatedTaskId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Status>().HasData(
            new Status { Id = 1, Name = "Yapılacak", Order = 1 },
            new Status { Id = 2, Name = "Devam Ediyor", Order = 2 },
            new Status { Id = 3, Name = "Bitti", Order = 3 }
        );

        modelBuilder.Entity<CustomCell>()
            .HasIndex(c => new { c.RowId, c.ColumnId })
            .IsUnique();

        modelBuilder.Entity<CustomCell>()
            .HasOne(c => c.Row)
            .WithMany()
            .HasForeignKey(c => c.RowId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<CustomCell>()
            .HasOne(c => c.Column)
            .WithMany()
            .HasForeignKey(c => c.ColumnId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<CustomRow>()
            .HasOne(r => r.ParentRow)
            .WithMany()
            .HasForeignKey(r => r.ParentRowId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<CustomColumn>()
            .HasOne(c => c.ParentRow)
            .WithMany()
            .HasForeignKey(c => c.ParentRowId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Tag>()
            .HasIndex(t => t.Name)
            .IsUnique();

        modelBuilder.Entity<Tag>()
            .HasOne(t => t.CreatedBy)
            .WithMany()
            .HasForeignKey(t => t.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<CustomCell>()
            .HasMany(c => c.Tags)
            .WithMany(t => t.Cells)
            .UsingEntity(j => j.ToTable("CustomCellTags"));

        // A task can be purged from the trash, but its generated reports are a historical
        // record and should keep existing (with a dangling task link) rather than disappear.
        modelBuilder.Entity<TaskReport>()
            .HasOne(r => r.TaskItem)
            .WithMany()
            .HasForeignKey(r => r.TaskItemId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<TaskReport>()
            .HasOne(r => r.GeneratedBy)
            .WithMany()
            .HasForeignKey(r => r.GeneratedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<ActivityLog>()
            .HasOne(a => a.User)
            .WithMany()
            .HasForeignKey(a => a.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        // Same as TaskReport: a purged task shouldn't take its activity history with it.
        modelBuilder.Entity<ActivityLog>()
            .HasOne(a => a.TaskItem)
            .WithMany()
            .HasForeignKey(a => a.TaskItemId)
            .OnDelete(DeleteBehavior.SetNull);

        // SQLite doesn't persist DateTime.Kind, so values come back as Unspecified.
        // Force Utc on read/write so JSON serialization includes the "Z" suffix and
        // the frontend converts to local time correctly instead of misreading it as local.
        var utcConverter = new ValueConverter<DateTime, DateTime>(
            v => v.Kind == DateTimeKind.Utc ? v : v.ToUniversalTime(),
            v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
        var nullableUtcConverter = new ValueConverter<DateTime?, DateTime?>(
            v => v.HasValue ? (v.Value.Kind == DateTimeKind.Utc ? v.Value : v.Value.ToUniversalTime()) : v,
            v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : v);

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var property in entityType.GetProperties())
            {
                if (property.ClrType == typeof(DateTime))
                {
                    property.SetValueConverter(utcConverter);
                }
                else if (property.ClrType == typeof(DateTime?))
                {
                    property.SetValueConverter(nullableUtcConverter);
                }
            }
        }
    }
}
