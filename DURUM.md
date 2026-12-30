# DURUM (güncelleme: 21 Aralık 2026, oturum sonu devri)

Yeni oturum yalnızca bu dosya + `CLAUDE.md` ile kaldığı yerden devam edebilmeli. Bir iş bitince / karar alınca burası güncellenir. Biten işin ayrıntısı git geçmişinde ve `docs/` altındadır.

**Odak (bkz. `docs/KARARLAR.md`):** canlıya çıkış ertelendi; proje iki ders için hazırlanıyor. (1) **COEN423 güvenlik, Option 3, bireysel** (şimdi): plan `docs/guvenlik/PLAN.md`. (2) **Design Engineering:** hoca projeyi beğendi, yalnız **İngilizce dil seçeneği** eksik; **güvenlik işi bittikten sonra** yapılacak.

## Nerede kaldık

- **Kod tarafı bitti:** güvenlik bulguları **B-01…B-14 hepsi kapandı** (`xlsx` kaldırıldı, `npm audit` 0; B-13 / B-14 ZAP taramasından çıktı). Backend testleri **255/255**, Frontend Vitest **14/14** (güvenlik raporunun yazıldığı andaki sayılar; i18n işinden sonra 258 / 90, rapordaki 255 / 14 ifadeleri teslimden önce güncellenmeli), `npm run build` hatasız. **ZAP aktif taraması yapıldı** (48 bin istek, 3 düşük / bilgi uyarısı; `docs/guvenlik/OLCUMLER.md`). **30 Aralık 2026'da push edildi** (kökte `README.md` eklendi; Dependabot artık etkin, PR açabilir). CV bu depoya bağlantı veriyor (herkese açık). Uzak depo: github.com/ermdn007/Project-Management-System.
- **Gerçek veritabanı** (`Backend/projetakip.db`): B-04 migration'ı uygulandı (önce özdeş yedek `Backend/backups/B04-migration-oncesi_2026-12-21.db`), uygulama açılışı doğrulandı. Bundan sonraki her migration'dan önce yine yedek al (yedek betiği 30 günden eski yedekleri siler; elle kopyala).
- **Bulgu kaydı:** `docs/guvenlik/BULGULAR.md` (her bulgu: ne, kanıt, önce/sonra, sınır). Kanıt betikleri ve çıktıları `docs/guvenlik/kanit/` (`probe1…9`, `bench_*`). **Güvenlik mekanizmaları rehberi:** `docs/guvenlik/MEKANIZMALAR.md` (auth, yetki, dosya, token, başlıklara dokunmadan önce oku).
- Özellik tarafı büyük ölçüde hazır (görevler, özel tablo, günlük iş kaydı, notlar + ekler, etiketler, raporlar, aktivite günlüğü, çöp kutusu, bildirimler, takvim, roller, Excel aktarımı, görev bazlı yetki, tema / ayar / gizlilik sayfaları).

## Sıradaki ilk adım

**Hazırlık tamam; teslimden / sunumdan önce geliştirici ile gözden geçirme konuşulacak** (geliştirici 21 Aralık'ta "bu haliyle iyi" dedi). Hazır olanlar:
- **Rapor:** `docs/guvenlik/rapor/RAPOR.md` → `node docs/guvenlik/rapor/pdf_olustur.mjs docs/guvenlik/rapor/Report.pdf` (18 sayfa, içindekilerde sayfa numarası; araçlar proje dışı `~/pdf-tools`, PyMuPDF `~/pdf-tools/py`). Kontrol edildi: tüm sayfalar gözle, kurum adı / kişisel e-posta taraması temiz.
- **Sunum:** `docs/guvenlik/sunum/Presentation.pptx` (10 slayt, konuşma notlu, ~9 dk; geliştirici açtı, grafik tamam). Yeniden üretim: `node docs/guvenlik/sunum/sunum_olustur.js`. `.pptx` ve `.pdf` git'te değil.
- **Paket:** `docs/guvenlik/TESLIM.md` (içerik, komutlar, kontrol listesi); betik `kanit/paket_hazirla.py` (rapor + `Diagrams/` dahil, temiz kopyada doğrulandı). **Desktop'a üretilmedi.**
- **Kanıt ve ölçümler:** `docs/guvenlik/` (BULGULAR, RISK_TABLOSU, OLCUMLER, KAYNAKLAR, kanit/). Backend 255, Vitest 14, `npm audit` 0.

**Teslimden önce açık kalanlar (geliştiriciye ait):**
1. `KAYNAKLAR.md`'deki 8 akademik adayı açıp doğrulamak; yanlış çıkanın atfı metinden çıkarılır, eksik künyeler (sayfa, DOI) tamamlanır; rapordaki Sınırlar'ın son maddesi güncellenir.
2. Kapakta teslim tarihi (Week 13'ten 1 hafta önce) ve proje başlığı onayı; kalan `[TODO]` yorumları.
3. Risk puanlarını (benim taslağım) gözden geçirmek; raporu / İngilizceyi okumak.
4. Sunumu prova etmek (süre), demo için `lab_kur.sh` denemesi.
5. Teslim kanalı (hoca bildirecek). Türkçe notlar pakete girmesin (öneri; `--with-notes` ile eklenebilir).
6. Küçük kararlar: Ziyaretçi rapor oluşturabilsin mi; durum adlarına karakter kısıtı (zorunlu değil).

**Teklif edilip yapılmayanlar (geliştirici istemedi / ertelendi):** SQLi / XSS için bilerek zafiyetli küçük gösterim (kripto gösterimi gibi, gerçek uygulamaya dokunmadan); sunum için olası soru-cevap hazırlığı; ekran görüntüleri.

**İngilizce dil seçeneği (Design Engineering dersi): BİTTİ (21 Aralık 2026).** react-i18next; İngilizce varsayılan + yedek dil, Türkçe ikinci dil, seçim Ayarlar'da (`localStorage`). Sözlükler ekran başına `Frontend/src/i18n/locales/<dil>/<ad>.json` (Vite birleştirir); `locales.test.ts` iki dilin anahtar ve `{{değişken}}` eşitliğini denetler. Tarihler `lib/dateLocale.ts` (tr-TR / en-GB). **Backend hata yanıtı** artık `{ message (İngilizce yedek), code, args }`; 35 kod `Backend` içinde, çeviri `errors.json` (en/tr); ön yüz `lib/apiError.ts` ile çevirir, kod yoksa `message`'a düşer; giriş hatası iki durumda da aynı kod (`auth.invalidCredentials`). Çeviri ve hata kodu işini DeepSeek işçisi yaptı, farklar Opus tarafından okundu, testler + tarayıcı + gerçek HTTP yanıtı doğrulandı. Backend 258, Vitest 171 geçer.
- **Veritabanında Türkçe saklı cümleler** (bildirim, aktivite günlüğü, çöp kutusu etiketi) ön yüzde **kalıp eşleştirmesiyle** çevrilir (`lib/serverMessages.ts`; şablonlar `locales/tr/serverMessages.json`, İngilizcesi `en` dosyasında; eski kayıtlar da çevrilir, veritabanı değişmedi). Backend cümlesi değişirse eşleşme kopar (Türkçe görünür); `serverMessages.test.ts` kayma testi şablonların `Backend/Modules` içinde durduğunu denetler, **backend'deki bir bildirim / aktivite cümlesini değiştirince ya da yenisini eklerken şablonu da güncelle**. `deriveTaskSection` ve `subtitleContext === 'Günlük görev'` gibi kimlik karşılaştırmaları özgün Türkçe metinle çalışır, çevrilmez. Hazır durum adları (`Yapılacak`, `Devam Ediyor`, `Bitti`, `Günlük Görevler`) `lib/statusLabel.ts` ile gösterimde çevrilir, veritabanındaki ad değişmez.
- Bilinçli sınırlar: aktivite günlüğünün sunucu tarafı arama kutusu Türkçe metinde arar; görev / kullanıcı / durum (kullanıcının eklediği) adları veridir; `'Günlük Görevler'`, `'Günlük görev'` kimlik karşılaştırmaları Türkçe kaldı; kod yorumları Türkçe kaldı; gizlilik metninin İngilizcesi Türkçe taslağın çevirisidir, hukuki onay ister; ilk Admin'in adı "Sistem Yöneticisi" (veri).
- Yeni dil / yeni metin eklerken: `locales/en/<ad>.json` + `locales/tr/<ad>.json` aynı anahtarlarla; `npm test` eksik anahtarı yakalar. Yeni backend hatası: `ValidationException("area.reason", "English message", new { arg })` + `errors.json` her iki dilde.
- Kalan: Türkçe ekranların tarayıcıda gözle genel turu (yalnız Ayarlar, Profil ve ana akış denendi); işçi akışı dersi: işçi worktree'sini silmeden önce `node_modules` bağlantısı kaldırılır (hafıza `feedback_worktree_junction_remove`).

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
