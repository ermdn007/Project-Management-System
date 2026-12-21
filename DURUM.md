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

1. **Güvenlik taraması (ilk adım):** kodu okuyup (kimlik doğrulama, yetki / IDOR, dosya yükleme, JWT saklama, XSS, başlıklar / CORS) yerelde ZAP + elle test; bulgular `docs/guvenlik/BULGULAR.md` (ilk bulguyla açılır). Tüm zafiyet maddeleri henüz **tahmin**, doğrulanmadı.
2. Bulguları risk tablosuna dök, düzelt, önce/sonra ölç; sonra rapor (İngilizce PDF) + sunum. Uygulama zaten iyi korunuyorsa "önce/sonra" için ayrı `security-lab` dalı seçeneği var (geliştiriciye sorulur).
3. İngilizce dil seçeneği (i18n; kütüphane seçimi öncesi geliştiriciye sorulur).

Bekleyen (ders işi sonrası): tarih aralığı kontrolü (UI'ye bakıp sorulacak), Postgres/Docker, dağıtım.

## Açık sorular

- Kurum nerede barındıracak (kendi sunucusu mu, bulut mu)? 3-5. maddeler buna bağlı.
- Aydınlatma metnini kim hukuken onaylayacak?
- `Project Fazs.txt`'deki fazların hepsi bitti mi? Dosya yalnız istek listesi, durum yazmıyor; geliştirici işaretlerse buraya taşınır.
