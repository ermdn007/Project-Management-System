# DURUM (güncelleme: 21 Aralık 2026, oturum sonu devri)

Yeni oturum yalnızca bu dosya + `CLAUDE.md` ile kaldığı yerden devam edebilmeli. Bir iş bitince / karar alınca burası güncellenir. Biten işin ayrıntısı git geçmişinde ve `docs/` altındadır.

**Odak (bkz. `docs/KARARLAR.md`):** canlıya çıkış ertelendi; proje iki ders için hazırlanıyor. (1) **COEN423 güvenlik, Option 3, bireysel** (şimdi): plan `docs/guvenlik/PLAN.md`. (2) **Design Engineering:** hoca projeyi beğendi, yalnız **İngilizce dil seçeneği** eksik; **güvenlik işi bittikten sonra** yapılacak.

## Nerede kaldık

- **Kod tarafı bitti:** güvenlik bulguları **B-01…B-14 hepsi kapandı** (`xlsx` kaldırıldı, `npm audit` 0; B-13 / B-14 ZAP taramasından çıktı). Backend testleri **255/255**, Frontend Vitest **14/14**, `npm run build` hatasız. **ZAP aktif taraması yapıldı** (48 bin istek, 3 düşük / bilgi uyarısı; `docs/guvenlik/OLCUMLER.md`). Git temiz, **push edilmedi** (Dependabot yapılandırması `.github/dependabot.yml` push edilince etkin olur). Uzak depo: github.com/ermdn007/Project-Management-System.
- **Gerçek veritabanı** (`Backend/projetakip.db`): B-04 migration'ı uygulandı (önce özdeş yedek `Backend/backups/B04-migration-oncesi_2026-12-21.db`), uygulama açılışı doğrulandı. Bundan sonraki her migration'dan önce yine yedek al (yedek betiği 30 günden eski yedekleri siler; elle kopyala).
- **Bulgu kaydı:** `docs/guvenlik/BULGULAR.md` (her bulgu: ne, kanıt, önce/sonra, sınır). Kanıt betikleri ve çıktıları `docs/guvenlik/kanit/` (`probe1…9`, `bench_*`). **Güvenlik mekanizmaları rehberi:** `docs/guvenlik/MEKANIZMALAR.md` (auth, yetki, dosya, token, başlıklara dokunmadan önce oku).
- Özellik tarafı büyük ölçüde hazır (görevler, özel tablo, günlük iş kaydı, notlar + ekler, etiketler, raporlar, aktivite günlüğü, çöp kutusu, bildirimler, takvim, roller, Excel aktarımı, görev bazlı yetki, tema / ayar / gizlilik sayfaları).

## Sıradaki ilk adım

**Risk tablosu yazıldı** (`docs/guvenlik/RISK_TABLOSU.md`); puanlar benim yargım, geliştiriciyle gözden geçirilecek (B-13 / B-14 dahil, toplam 139 → 51).

**Rapor iskeleti yazıldı:** `docs/guvenlik/rapor/RAPOR.md` (hocanın bölüm sırası; her bölümde hangi belgeden veri çekileceği yorum satırında; [TODO] yerleri boş). Kapak girildi (Erdem Duman, 22101830, hoca Ahmed Hussain; **teslim tarihi teslimden 1 hafta önce girilecek**). PDF yolu: Word / Pandoc / LaTeX kurulu değil; Chrome var, bu yüzden Markdown → HTML → Chrome ile PDF (araç proje dışında kurulur). Teslim paketi hazır: `docs/guvenlik/TESLIM.md` (içerik / dışlama, komutlar, kontrol listesi, açık kararlar), betik `kanit/paket_hazirla.py` (temiz kopyada doğrulandı; Desktop'a **üretilmedi**, geliştirici üretecek). Kurum adı raporda / pakette yok (onaylandı). **Kaynak adayları bulundu:** `docs/guvenlik/KAYNAKLAR.md` (8 akademik + 4 destekleyici; hiçbiri geliştirici tarafından doğrulanmadı, eksik künyeler işaretli). **Kriptografi gösterimi yapıldı:** `kanit/kripto_demo/` + `probe10_jwt_imza.py`, sonuçlar `OLCUMLER.md`. **Rapor yazıldı** (`docs/guvenlik/rapor/RAPOR.md`, ~7200 kelime, 14 bölüm + ek, 2 şekil, 12 atıf) ve **PDF üretimi çalışıyor** (`node docs/guvenlik/rapor/pdf_olustur.mjs <çıktı.pdf>`, 18 sayfa; araç `~/pdf-tools`, proje dışı). Açık: **[TODO]'lar** (teslim tarihi, proje başlığı onayı, kaynak künyeleri), geliştiricinin **kaynak doğrulaması** ve **risk puanı gözden geçirmesi**, İngilizce akıcılık okuması, içindekiler sayfa numarası yok, ekran görüntüsü yok. **Sunum hazır:** `docs/guvenlik/sunum/Presentation.pptx` (10 slayt, her slaytta konuşma notu ve süre; `node docs/guvenlik/sunum/sunum_olustur.js` ile yeniden üretilir; Pptx git'te değil, elle düzenlenirse kopyasını sakla). Düzen Chrome önizlemesiyle denetlendi, dosya doğrulaması geçti; **PowerPoint'te açılıp bakılmadı**, yerel grafik (slayt 8) yalnız PowerPoint çizer. Sıradaki: geliştirici raporu ve sunumu okur, kaynakları doğrular, prova yapar; sonra paket. Rapor ayrıntısı (hocanın istediği bölümler):

Rapor (İngilizce PDF; ders gereksinimi `docs/guvenlik/PLAN.md`: kapak, giriş, problem, hedefler, literatür **en az 5 akademik kaynak** (kaynakları geliştirici doğrular, uydurma kaynak yazılmaz), metodoloji, sistem tanımı, tehdit / zafiyet analizi, risk tablosu, uygulama / önce-sonra, sonuçlar, öneriler, sınırlar, kaynakça) → **sunum** (7-10 dk, Week 13/14) → **İngilizce dil seçeneği** (react-i18next önerildi, kütüphane eklemeden önce geliştiriciye sorulur; kapsam: ≈43 dosya, ≥400 Türkçe metin, 15 `tr-TR` tarih yeri, backend hata mesajları; aktivite günlüğü metinleri veritabanında Türkçe saklı, bilinçli sınır).

## Geliştiriciye sorulacak / açık

- **Ziyaretçi herkese açık görevde rapor oluşturabilsin mi?** (şimdilik oluşturabiliyor; ders önceliği nedeniyle açık not, `docs/KARARLAR.md`).
- **Denenmeyen / sınır:** ZAP yalnız Admin jetonuyla koşuldu; gerçek bozuk / kötü amaçlı Excel dosyası, yük / DoS denenmedi. ZAP'ın saklanan 3 uyarısı "kabul edildi" (gerekçe `OLCUMLER.md`); durum adına karakter kısıtı eklenip eklenmeyeceği geliştirici kararı (savunma derinliği, zorunlu değil).
- Ek türü izin listesi (png, jpg, gif, webp, mp4, webm, pdf, Office, zip, txt, csv) benim önerimdi; değiştirilebilir (`Backend/Common/FileTypePolicy.cs` + `Frontend/src/lib/attachmentFiles.ts`).

## Nasıl çalıştırılır / doğrulanır

- Testler: `cd Backend.Tests && dotnet test` (önce çalışan backend'i kapat; backend aç/kapa izni kalıcı, hafıza `feedback_backend_start_stop`). Frontend: `cd Frontend && npm run build` + `npm run lint`.
- **İzole güvenlik laboratuvarı** (boş DB, `localhost:5199`; gerçek `projetakip.db` kullanılmaz): `sh docs/guvenlik/kanit/lab_kur.sh` (başlık yorumlarında arayüz, kapatma ve giriş bilgisi var). Probe: `cd /tmp && python -I <repo>/docs/guvenlik/kanit/probeN_*.py`. Probe'lar `Backend/Uploads`'a küçük test dosyaları bırakır; işten sonra yalnız kendi oluşturduklarını sil (son N dakikada, küçük boyutlu).
- Tarayıcı denemesi: ekran görüntüsü yerine `find` / `read_page` tercih et; **görev detay sayfasında ekran görüntüsü aracı zaman aşımına uğruyor** (boş görevde bile; B-06'dan bağımsız, nedeni araştırılmadı, gerçek tarayıcıda sorun var mı bilinmiyor).

## Canlıya hazırlık (BEKLEMEDE; ders işi önce)

Gizli bilgi (user-secrets / ortam değişkeni) yapıldı. KVKK kodu yazıldı, **aydınlatma metni hukuki onay bekliyor**. SQLite → Postgres config anahtarı var, geçilmedi (bu ortamda Postgres / Docker yok); `appsettings.Production.json` Postgres seçer. Dockerfile var, hiç derlenip çalıştırılmadı. Yedek betiği var, zamanlama için gerçek sunucu gerek. Ters vekil arkasında IP için `ForwardedHeaders` eklenmeli (hız sınırı). Arayüz (React) için CSP yok (barındırma kararına bağlı). Hafıza: `ankara_sanayi_odasi_production_readiness`.

Bekleyen küçük işler: başlangıç > bitiş tarihi kontrolü yok (arayüzde tarihler elle, adım adım düzenlendiği için bilerek eklenmedi; eklenecekse önce arayüze bakılıp sorulur). Açık sorular: kurum nerede barındıracak, aydınlatma metnini kim onaylayacak, `Project Fazs.txt` fazları bitti mi.
