using System.Security.Claims;
using Backend.Data;
using Microsoft.EntityFrameworkCore;

namespace Backend.Modules.Auth;

// B-04: JWT kendi başına iptal edilemez (7 gün geçerli). Bu sınıf her istekte token'ı veritabanındaki
// kullanıcı kaydıyla karşılaştırır: kullanıcı silinmiş / anonimleştirilmişse ya da parola değişimiyle
// sürüm artmışsa token reddedilir; rol token'daki değil veritabanındaki güncel rol olur (rol düşürme
// anında etki eder). Bedeli: istek başına bir ek sorgu (ölçüm: docs/guvenlik/kanit/bench_*).
public static class TokenRevocation
{
    public const string VersionClaim = "ver";

    // Token geçerliyse güncel rolü, iptal edilmişse null döner.
    public static async Task<Role?> ValidateAsync(AppDbContext db, ClaimsPrincipal principal)
    {
        if (!int.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
        {
            return null;
        }

        // Sürüm claim'i olmayan (bu özellikten önce verilmiş) token sürüm 0 sayılır; ilk parola
        // değişiminde sürüm 1 olur ve o token'lar da düşer.
        var tokenVersion = int.TryParse(principal.FindFirstValue(VersionClaim), out var parsed) ? parsed : 0;

        var current = await db.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new { u.Role, u.TokenVersion, u.AnonymizedAt })
            .FirstOrDefaultAsync();

        if (current is null || current.AnonymizedAt is not null || current.TokenVersion != tokenVersion)
        {
            return null;
        }

        return current.Role;
    }
}
