# DURUM (güncelleme: 21 Aralık 2026)

**Odak değişti (bkz. `docs/KARARLAR.md`):** canlıya çıkış ertelendi; proje iki ders için hazırlanıyor: (1) COEN423 güvenlik, Option 3, bireysel, plan `docs/guvenlik/PLAN.md`; (2) Design Engineering: yalnız İngilizce dil seçeneği eksik.

Yeni oturum yalnızca bu dosya + `CLAUDE.md` ile kaldığı yerden devam edebilmeli. Bir iş bitince / karar alınca burası güncellenir.

## Nerede kaldık

- Özellik tarafı büyük ölçüde hazır: görevler, özelleştirilebilir tablo, günlük iş kaydı, görev/genel notlar + dosya ekleri, etiketler, raporlar, aktivite günlüğü, çöp kutusu, bildirimler, takvim, rol/geçici rol, Excel içe/dışa aktarım, görev bazlı yetki, tema/ayarlar/gizlilik sayfası.
- Son commit: son iş: kalan modül testleri + etiket büyük/küçük harf düzeltmesi. Git temiz, push edilmedi. Uzak depo: github.com/ermdn007/Project-Management-System.
- Backend testleri 179/179 geçiyor.
- Bu oturumda proje düzeni kuruldu (`CLAUDE.md`, `DURUM.md`) ve Tasks testleri eklendi (63 yeni test). Commit izni kalıcı verildi; push yalnız istenince.

## Canlıya hazırlık (hafızadaki sıra) ve gerçek durum

| # | Madde | Durum |
|---|---|---|
| 1 | Gizli bilgi | Yapıldı. JWT anahtarı user-secrets'ta; `appsettings.json` içinde boş. Git geçmişi tarandı, geçmişte gerçek anahtar yok. |
| 2 | KVKK | Kodu yazıldı (anonimleştirme, veri dışa aktarma, aydınlatma sayfası, bildirim temizliği). **Aydınlatma metni hukuki gözden geçirme bekliyor.** |
| 3 | SQLite → Postgres | Config anahtarı var, **geçiş yapılmadı** (bu ortamda Postgres/Docker yok, doğrulanamadı). |
| 4 | Dağıtım | `Backend/Dockerfile` ve `appsettings.Production.json` şablonu var, **hiç derlenip çalıştırılmadı.** Frontend `baseURL` artık `VITE_API_URL`'den okunuyor (`Frontend/.env.example`). Barındırma, HTTPS, alan adı, CORS kararı yok. |
| 5 | Yedek | Betik var ve bir kez çalıştı. Zamanlama (Task Scheduler) için gerçek sunucu gerek. |
| 6 | Test | 179 test: Auth, Users'ın bir kısmı, Tasks, CustomTable, RoutineWorkLog, TaskNotes, Reports, Tags, Trash. Eksik: controller'ların çoğu (ince), CustomTable'da renk/yeniden adlandırma varyantları, bildirim ve aktivite günlüğü metinleri. |

## Tasks testlerinin ortaya çıkardığı açıklar

- **Kapatıldı:** etiket eşleşmesi kültüre duyarlıydı (Türkçe sunucuda `ACIL`/`Acil` kopya etiket üretirdi), `ToLowerInvariant` ile düzeltildi. **Kapatıldı:** boş / boşluk başlık artık `ValidationException` (400) veriyor (create + update; 2 test).
- **Kapatılmadı, bilerek:** başlangıç > bitiş tarihi kontrolü yok. Arayüzde tarih alanları elle, adım adım düzenleniyor; sert kontrol düzenleme sırasını bozabilir. Eklenecekse önce arayüz davranışına bakılıp geliştiriciye sorulur.
- **Düzeltme gerekmiyor:** `SetEditorsAsync` yetkiyi serviste değil controller'daki `[Authorize(Roles="Admin")]` ile alıyor; tek çağıran o controller. Yeni bir çağıran eklenirse servise kontrol konur.
- **Düzeltme gerekmiyor:** durum silerken çöp kutusundaki görevlerin de sayılması doğru; sayılmasa çöpten geri alınan görev silinmiş duruma bağlı kalırdı.

## Sıradaki iş

Test yüklemeleri `Backend/Uploads`'a düşer, işten sonra silinir.

**Bitti (21 Aralık):** B-01…B-07, B-09…B-12 düzeltildi (B-08 kısmen: `xlsx` açık), test (backend 200/200), build, lab ölçümü ve tarayıcı denemesi tamam; kanıt `docs/guvenlik/kanit/probe2_*`, ayrıntı `docs/guvenlik/BULGULAR.md`. Lab (5174 / 5199) kapatıldı; gerekirse yeniden kurma: `dotnet ef database update --connection <yol>` + ortam değişkenleri (`ConnectionStrings__Default`, `Jwt__Key`, `Bootstrap__AdminEmail/Password`, `Cors__FrontendOrigin`) ile `dotnet run --no-launch-profile`. **Gerçek `projetakip.db` kullanılmaz.**

Sıradaki:
0. **B-04 migration'ı gerçek veritabanına uygulandı (21 Aralık):** önce özdeş yedek `Backend/backups/B04-migration-oncesi_2026-12-21.db` (yedek betiği 30 günden eski yedeği sildiği için elle kopyalandı), sonra `dotnet ef database update`; 9 kullanıcının hepsinde `TokenVersion = 0`, uygulama açılışı doğrulandı.
0b. **B-06 bitti.** Kalan: B-05 (token URL'de), B-07 (dosya türü), B-08 (bağımlılıklar) için kapsam geliştiriciyle konuşulur; rapor için 5-6 ana bulgu yeter (B-01…B-04, B-06, B-09 hazır). Gözlem: görev sayfasında "Göster" düğmesine basınca tarayıcı otomasyonu takılıyor (B-06'dan bağımsız; nedeni araştırılmadı, belki bir iletişim penceresi).
1. **Kalan denemeler yapıldı** (B-10…B-12, yatay yetki, XSS, hata sızması, dosya adı hileleri; ayrıntı BULGULAR). Denenmedi: Excel içe aktarma içeriği, ZAP (kurulu değil; Java var, Docker yok; kurulum geliştiriciye sorulacak).
2. **Kararlar (21 Aralık):** B-05 / B-07 / B-08 uygulandı. Açık: `xlsx` (SheetJS CDN paketine geçilsin mi, geliştiriciye sorulacak) ve Ziyaretçi-rapor sorusu (`docs/KARARLAR.md`). **İngilizce dil seçeneği güvenlik işi bittikten sonra.** Sırada: risk tablosu (`docs/guvenlik/RISK_TABLOSU.md`, olasılık × etki) → rapor (İngilizce PDF) + sunum → dil seçeneği. Güvenlik mekanizmaları rehberi: `docs/guvenlik/MEKANIZMALAR.md`.
3. Düzelt, önce/sonra ölç, test ekle; sonra rapor (İngilizce PDF) + sunum; İngilizce dil seçeneği (kütüphane seçimi öncesi sorulur).

Bekleyen (ders işi sonrası): tarih aralığı kontrolü (UI'ye bakıp sorulacak), Postgres/Docker, dağıtım.

## Açık sorular

- Kurum nerede barındıracak (kendi sunucusu mu, bulut mu)? 3-5. maddeler buna bağlı.
- Aydınlatma metnini kim hukuken onaylayacak?
- `Project Fazs.txt`'deki fazların hepsi bitti mi? Dosya yalnız istek listesi, durum yazmıyor; geliştirici işaretlerse buraya taşınır.
