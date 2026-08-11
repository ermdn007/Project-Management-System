using Backend.Data;
using Microsoft.EntityFrameworkCore;

namespace Backend.Modules.Notifications;

// KVKK saklama-süresi prensibi: bildirimler kalıcı bir denetim kaydı değil, geçici bir
// gelen kutusu — asıl kalıcı kayıt ActivityLog'da tutulduğu için burada süresiz saklamanın
// bir gerekçesi yok. ActivityLog kasıtlı olarak buraya dahil değil (bkz. ActivityLogController).
public class NotificationCleanupService(IServiceScopeFactory scopeFactory) : BackgroundService
{
    private static readonly TimeSpan CheckInterval = TimeSpan.FromHours(6);
    private const int RetentionDays = 180;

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

        var expired = await db.Notifications.Where(n => n.CreatedAt < cutoff).ToListAsync(ct);
        db.Notifications.RemoveRange(expired);

        await db.SaveChangesAsync(ct);
    }
}
