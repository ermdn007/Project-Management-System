# Güvenlik mekanizmaları: ne var, nerede, neye dokunulmaz

Kodu okumak "ne yapıldığını" gösterir; "neden böyle" ve "neyi bozmamak gerek" burada yazılı. Yeni özellik eklerken ya da bir şeyi çıkarırken önce ilgili satıra bak. Ayrıntı ve kanıt: `BULGULAR.md`, kararların nedeni: `../KARARLAR.md`.

## Kimlik doğrulama ve oturum
- **Hesap açma** (B-01): herkese açık kayıt YOK. Hesabı Admin açar (`POST /api/users`, `UsersController.CreateUser`), ilk Admin yalnız boş veritabanında `Bootstrap__AdminEmail/AdminPassword` yapılandırmasından gelir (`Program.cs` + `AuthService.EnsureBootstrapAdminAsync`). *Dokunma:* bir `register` ucu geri eklenirse ilk-kullanıcı-Admin riski döner.
- **Girdi doğrulama** (B-02): `Auth/AccountInputValidator.cs` (parola ≥ 10 karakter ve ≤ 72 bayt: BCrypt sınırı; e-posta biçimi; boş ad). Hesap oluşturan ve parola değiştiren her yol buradan geçmeli.
- **Giriş hız sınırı** (B-03): `Program.cs` `AddRateLimiter` + `[EnableRateLimiting("login")]` (IP başına dakikada 10; `RateLimit:LoginPerMinute`). Parola değiştirme ucu aynı politikayı paylaşır. Hesap kilidi bilerek YOK (başkasının hesabını kilitleme riski). Ters vekil arkasında IP için `ForwardedHeaders` gerekir (dağıtımda eklenecek).
- **Token iptali ve rol** (B-04): `Auth/TokenRevocation.cs` + `Program.cs` `OnTokenValidated`. Her istekte token'daki `ver` claim'i `User.TokenVersion` ile karşılaştırılır (parola değişince artar), anonimleştirilmiş / silinmiş kullanıcı reddedilir ve **rol token'dan değil veritabanından** alınır. *Dokunma:* `ICurrentUserService.Role` bu yüzden güvenilir; rolü başka bir yerden okuyan kod yazma. Parola değiştirince taze token döner (kendi oturumunu düşürme).
- **Parola değiştirme** (B-09): `PUT /api/users/me/password` → `AuthService.ChangePasswordAsync`.
- **Token adreste değil** (B-05): ek indirmede `?access_token=` kabulü kaldırıldı; arayüz `lib/api.ts` `fetchFileBlob` ile başlıkla indirir (`features/tasks/useBlobUrl.ts`, `NoteAttachments.tsx`). *Dokunma:* `<img src=...>`'ye token ekleyen bir kısayol geri getirme.

## Yetki
- Roller: Admin, TamYetki, CalismaYetkisi, Ziyaretci (`Auth/Role.cs`). Özel görevler `TaskVisibility` ile süzülür; ilgisiz kullanıcı özel görevin hiçbir ucuna erişemez (kanıt: `kanit/probe6_*`).
- **Ziyaretçi yalnızca görüntüler** (B-10): servis katmanında `currentUser.IsVisitor` → `ForbiddenException` (CustomTable, RoutineWorkLog, genel notlar). *Dokunma:* yeni bir yazma servisi eklerken aynı kontrolü koy; arayüzde gizlemek yetmez. Açık soru: Ziyaretçi'nin rapor oluşturması (bkz. KARARLAR).

## Veri ve dosya
- **Ek türü** (B-07, B-12): `Common/FileTypePolicy.cs` izin listesi + içerik başlığı denetimi, içerik türünü sunucu belirler; `FileStorageService.SaveAsync` uygular. Arayüzdeki liste (`lib/attachmentFiles.ts`) yalnız erken uyarı içindir, sunucudaki liste esastır. Yeni tür eklerken ikisini de güncelle (+ test). Eski kayıtlar (liste öncesi yüklenenler) olduğu gibi saklı.
- **API yanıt başlıkları** (B-06): `Common/SecurityHeadersMiddleware.cs` (nosniff, DENY, no-referrer, deny-all CSP, no-store, Permissions-Policy); `Server` başlığı kapalı; HSTS yalnız geliştirme dışı. Arayüzü sunan sunucunun CSP'si ayrı (henüz yok).
- **Hata yanıtları** (B-11): `Program.cs` `InvalidModelStateResponseFactory` iç tür adlarını sızdırmaz; `UseExceptionHandler` 403/400'ü üretir ve başlıkları yeniden ekleyen ara katmanla birlikte çalışır.
- **Bağımlılıklar** (B-08): `npm audit` / `dotnet list package --vulnerable`; Excel için `read-excel-file` + `write-excel-file` (`Frontend/src/lib/spreadsheetFiles.ts`); eski `xlsx` kütüphanesi bilerek kaldırıldı, geri eklenmez. İçe aktarma yalnız `.xlsx` ve `.csv` (eski `.xls` reddedilir). İçe aktarma / geri alma sunucuda **boyut sınırlıdır** (`CustomTableService.MaxRestore*`: 5.000 satır, 100 kolon, 2.000 karakter); arayüzdeki sınır yalnız erken uyarıdır, ikisini aynı tut. *Dokunma:* sınırı kaldırma; tablo yazan yeni uç ekliyorsan `EnsureWithinLimits` benzeri bir sınır koy. Beklenen istisnaları HTTP koduna `Backend/Common/ApiErrorMapper.cs` çevirir (403 / 400 / 409); yeni beklenen istisna türü orada eşlenir. Güvenlik ara katmanı Swagger'dan **önce** kayıtlıdır (sırayı bozma). Otomatik tarama: `docs/guvenlik/kanit/zap_calistir.sh` (yalnız lab).

## Test ve kanıt nerede
- Birim / servis testleri: `Backend.Tests/` (`AuthServiceTests`, `TokenRevocationTests`, `SecurityHeadersTests`, `FileStorageServiceTests`, `UsersControllerTests`…). Entegrasyon testi altyapısı yok; uç davranışı için izole laboratuvar probları: `kanit/probe*_*.py` (+ önce / sonra çıktıları).
- Laboratuvarı yeniden kurmak: `DURUM.md` "Yarım iş / Bitti" bölümü ve `KARARLAR.md`. Gerçek `projetakip.db` ile deneme yapılmaz.
