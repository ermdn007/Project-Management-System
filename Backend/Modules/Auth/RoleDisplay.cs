namespace Backend.Modules.Auth;

public static class RoleDisplay
{
    public static string Name(Role role) => role switch
    {
        Role.Admin => "Admin",
        Role.TamYetki => "Tam Yetki",
        Role.CalismaYetkisi => "Çalışma Yetkisi",
        Role.Ziyaretci => "Ziyaretçi",
        _ => role.ToString(),
    };
}
