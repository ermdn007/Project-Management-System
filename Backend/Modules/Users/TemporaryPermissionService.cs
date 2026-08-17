using Backend.Data;
using Backend.Modules.Auth;
using Backend.Modules.Notifications;
using Microsoft.EntityFrameworkCore;

namespace Backend.Modules.Users;

/// Reverts a user's role back to what it was before a temporary permission grant,
/// once that grant's expiry passes — even if nobody has the admin screen open.
public class TemporaryPermissionService(IServiceScopeFactory scopeFactory) : BackgroundService
{
    private static readonly TimeSpan CheckInterval = TimeSpan.FromMinutes(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(CheckInterval);

        do
        {
            try
            {
                await RevertExpiredAsync(stoppingToken);
            }
            catch (Exception) when (!stoppingToken.IsCancellationRequested)
            {
                // A transient failure shouldn't stop future revert attempts.
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task RevertExpiredAsync(CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var notificationService = scope.ServiceProvider.GetRequiredService<NotificationService>();

        var now = DateTime.UtcNow;
        var expiredUsers = await db.Users
            .Where(u => u.TemporaryRoleExpiresAt != null && u.TemporaryRoleExpiresAt <= now)
            .ToListAsync(ct);

        if (expiredUsers.Count == 0)
        {
            return;
        }

        foreach (var user in expiredUsers)
        {
            var revertedRole = user.PreviousRole!.Value;
            user.Role = revertedRole;
            user.PreviousRole = null;
            user.TemporaryRoleExpiresAt = null;
            notificationService.Notify(user.Id, $"Geçici yetkinizin süresi doldu, rolünüz tekrar \"{RoleDisplay.Name(revertedRole)}\" oldu.", NotificationCategory.Expiry);
        }

        await db.SaveChangesAsync(ct);
    }
}
