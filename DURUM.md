# DURUM (güncelleme: 21 Aralık 2026)

Yeni oturum yalnızca bu dosya + `CLAUDE.md` ile kaldığı yerden devam edebilmeli. Bir iş bitince / karar alınca burası güncellenir.

## Nerede kaldık

- Özellik tarafı büyük ölçüde hazır: görevler, özelleştirilebilir tablo, günlük iş kaydı, görev/genel notlar + dosya ekleri, etiketler, raporlar, aktivite günlüğü, çöp kutusu, bildirimler, takvim, rol/geçici rol, Excel içe/dışa aktarım, görev bazlı yetki, tema/ayarlar/gizlilik sayfası.
- Son commit: `c8f208e` (Tasks testleri + boş başlık kontrolü). Git temiz, push edilmedi. Uzak depo: github.com/ermdn007/Project-Management-System.
- Backend testleri 78/78 geçiyor.
- Bu oturumda proje düzeni kuruldu (`CLAUDE.md`, `DURUM.md`) ve Tasks testleri eklendi (63 yeni test). Commit izni kalıcı verildi; push yalnız istenince.

## Canlıya hazırlık (hafızadaki sıra) ve gerçek durum

| # | Madde | Durum |
|---|---|---|
| 1 | Gizli bilgi | Yapıldı. JWT anahtarı user-secrets'ta; `appsettings.json` içinde boş. Git geçmişi tarandı, geçmişte gerçek anahtar yok. |
| 2 | KVKK | Kodu yazıldı (anonimleştirme, veri dışa aktarma, aydınlatma sayfası, bildirim temizliği). **Aydınlatma metni hukuki gözden geçirme bekliyor.** |
| 3 | SQLite → Postgres | Config anahtarı var, **geçiş yapılmadı** (bu ortamda Postgres/Docker yok, doğrulanamadı). |
| 4 | Dağıtım | `Backend/Dockerfile` ve `appsettings.Production.json` şablonu var, **hiç derlenip çalıştırılmadı.** Frontend `baseURL` sabit localhost. Barındırma, HTTPS, alan adı, CORS kararı yok. |
| 5 | Yedek | Betik var ve bir kez çalıştı. Zamanlama (Task Scheduler) için gerçek sunucu gerek. |
| 6 | Test | 78 test: Auth, Users'ın bir kısmı, Tasks (servis + controller; görünürlük, yetki, sonuçlandırma, soft delete, durum CRUD). CustomTable, RoutineWorkLog, Reports, TaskNotes, Tags, Trash test edilmedi. |

## Tasks testlerinin ortaya çıkardığı açıklar

- **Kapatıldı:** boş / boşluk başlık artık `ValidationException` (400) veriyor (create + update; 2 test).
- **Kapatılmadı, bilerek:** başlangıç > bitiş tarihi kontrolü yok. Arayüzde tarih alanları elle, adım adım düzenleniyor; sert kontrol düzenleme sırasını bozabilir. Eklenecekse önce arayüz davranışına bakılıp geliştiriciye sorulur.
- **Düzeltme gerekmiyor:** `SetEditorsAsync` yetkiyi serviste değil controller'daki `[Authorize(Roles="Admin")]` ile alıyor; tek çağıran o controller. Yeni bir çağıran eklenirse servise kontrol konur.
- **Düzeltme gerekmiyor:** durum silerken çöp kutusundaki görevlerin de sayılması doğru; sayılmasa çöpten geri alınan görev silinmiş duruma bağlı kalırdı.

## Sıradaki iş

Karar bekliyor (geliştirici seçer): (a) tarih aralığı kontrolü eklensin mi, (b) test kapsamını kalan modüllere genişletmek, (c) frontend `baseURL`'i ortam değişkenine almak (küçük, dağıtımın ön koşulu), (d) Postgres/Docker kurup 3-4. maddeyi doğrulamak.

## Açık sorular

- Kurum nerede barındıracak (kendi sunucusu mu, bulut mu)? 3-5. maddeler buna bağlı.
- Aydınlatma metnini kim hukuken onaylayacak?
- `Project Fazs.txt`'deki fazların hepsi bitti mi? Dosya yalnız istek listesi, durum yazmıyor; geliştirici işaretlerse buraya taşınır.
