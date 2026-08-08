using System.Security.Claims;

namespace Backend.Modules.Auth;

public interface ICurrentUserService
{
    int UserId { get; }
    Role Role { get; }
    bool IsAdmin { get; }
    bool IsFullAccess { get; }
    bool IsWorkAccess { get; }
    bool IsVisitor { get; }
    bool CanManageContent { get; }
}

public class CurrentUserService(IHttpContextAccessor accessor) : ICurrentUserService
{
    private ClaimsPrincipal User => accessor.HttpContext!.User;

    public int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public Role Role => Enum.Parse<Role>(User.FindFirstValue(ClaimTypes.Role)!);

    public bool IsAdmin => Role == Role.Admin;

    public bool IsFullAccess => Role == Role.TamYetki;

    public bool IsWorkAccess => Role == Role.CalismaYetkisi;

    public bool IsVisitor => Role == Role.Ziyaretci;

    // Admin ve Tam Yetki: proje/görev oluşturma, tablo sütun/durum yapısını değiştirme gibi
    // yapısal işlemler için ortak yetki seviyesi.
    public bool CanManageContent => IsAdmin || IsFullAccess;
}
