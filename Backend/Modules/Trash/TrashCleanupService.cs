using Backend.Data;
using Microsoft.EntityFrameworkCore;

namespace Backend.Modules.Trash;

/// Permanently removes anything in the recycle bin once it has been there for 30 days,
/// so purging happens on schedule even if nobody opens the trash page.
public class TrashCleanupService(IServiceScopeFactory scopeFactory) : BackgroundService
{
    private static readonly TimeSpan CheckInterval = TimeSpan.FromHours(6);
    private const int RetentionDays = 30;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(CheckInterval);

        do
        {
            try
            {
                await PurgeExpiredAsync(stoppingToken);
            }
            catch (Exception) when (!stoppingToken.IsCancellationRequested)
            {
                // A transient failure shouldn't stop future cleanup attempts.
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task PurgeExpiredAsync(CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var cutoff = DateTime.UtcNow.AddDays(-RetentionDays);

        var expiredTasks = await db.Tasks.Where(t => t.DeletedAt != null && t.DeletedAt < cutoff).ToListAsync(ct);
        db.Tasks.RemoveRange(expiredTasks);

        var expiredLogs = await db.RoutineWorkLogs.Where(w => w.DeletedAt != null && w.DeletedAt < cutoff).ToListAsync(ct);
        db.RoutineWorkLogs.RemoveRange(expiredLogs);

        var expiredColumns = await db.CustomColumns.Where(c => c.DeletedAt != null && c.DeletedAt < cutoff).ToListAsync(ct);
        db.CustomColumns.RemoveRange(expiredColumns);

        var expiredRows = await db.CustomRows.Where(r => r.DeletedAt != null && r.DeletedAt < cutoff).ToListAsync(ct);
        db.CustomRows.RemoveRange(expiredRows);

        await db.SaveChangesAsync(ct);
    }
}
