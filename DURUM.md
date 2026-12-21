# DURUM (güncelleme: 21 Aralık 2026, oturum sonu devri)

Yeni oturum yalnızca bu dosya + `CLAUDE.md` ile kaldığı yerden devam edebilmeli. Bir iş bitince / karar alınca burası güncellenir. Biten işin ayrıntısı git geçmişinde ve `docs/` altındadır.

**Odak (bkz. `docs/KARARLAR.md`):** canlıya çıkış ertelendi; proje iki ders için hazırlanıyor. (1) **COEN423 güvenlik, Option 3, bireysel** (şimdi): plan `docs/guvenlik/PLAN.md`. (2) **Design Engineering:** hoca projeyi beğendi, yalnız **İngilizce dil seçeneği** eksik; **güvenlik işi bittikten sonra** yapılacak.

## Nerede kaldık

- **Kod tarafı bitti:** güvenlik bulguları B-01…B-07 ve B-09…B-12 düzeltildi; **B-08 kısmen** (npm'de 6/7 uyarı ve NuGet kapandı, `xlsx` açık). Backend testleri **247/247**, `npm run build` hatasız. Git temiz, **push edilmedi**; son commit `c5d492f` (+ bu devir notu). Uzak depo: github.com/ermdn007/Project-Management-System.
- **Gerçek veritabanı** (`Backend/projetakip.db`): B-04 migration'ı uygulandı (önce özdeş yedek `Backend/backups/B04-migration-oncesi_2026-12-21.db`), uygulama açılışı doğrulandı. Bundan sonraki her migration'dan önce yine yedek al (yedek betiği 30 günden eski yedekleri siler; elle kopyala).
- **Bulgu kaydı:** `docs/guvenlik/BULGULAR.md` (her bulgu: ne, kanıt, önce/sonra, sınır). Kanıt betikleri ve çıktıları `docs/guvenlik/kanit/` (`probe1…9`, `bench_*`). **Güvenlik mekanizmaları rehberi:** `docs/guvenlik/MEKANIZMALAR.md` (auth, yetki, dosya, token, başlıklara dokunmadan önce oku).
- Özellik tarafı büyük ölçüde hazır (görevler, özel tablo, günlük iş kaydı, notlar + ekler, etiketler, raporlar, aktivite günlüğü, çöp kutusu, bildirimler, takvim, roller, Excel aktarımı, görev bazlı yetki, tema / ayar / gizlilik sayfaları).

## Sıradaki ilk adım

**Risk tablosunu yaz:** `docs/guvenlik/RISK_TABLOSU.md` (dosya henüz yok, ilk içerikle açılır). `BULGULAR.md`'deki her bulgu için: kimlik (B-xx), kısa ad, olasılık, etki, puan (olasılık × etki, 1-5 ölçeği; ölçek tanımı tabloda yazılı olsun), düzeltme durumu, kalan risk. Puanlar **benim yargım**, geliştiriciyle gözden geçirilir; ölçülmemiş şeyi ölçülmüş gibi yazma.

Sonra: **rapor** (İngilizce PDF; ders gereksinimi `docs/guvenlik/PLAN.md`: kapak, giriş, problem, hedefler, literatür **en az 5 akademik kaynak** (kaynakları geliştirici doğrular, uydurma kaynak yazılmaz), metodoloji, sistem tanımı, tehdit / zafiyet analizi, risk tablosu, uygulama / önce-sonra, sonuçlar, öneriler, sınırlar, kaynakça) → **sunum** (7-10 dk, Week 13/14) → **İngilizce dil seçeneği** (react-i18next önerildi, kütüphane eklemeden önce geliştiriciye sorulur; kapsam: ≈43 dosya, ≥400 Türkçe metin, 15 `tr-TR` tarih yeri, backend hata mesajları; aktivite günlüğü metinleri veritabanında Türkçe saklı, bilinçli sınır).

## Geliştiriciye sorulacak / açık

- **`xlsx` kütüphanesi** (Excel içe / dışa aktarma): npm'de yamalı sürüm yok; SheetJS'in resmi CDN paketine geçilsin mi? (harici adresten paket indirir, onay gerekir; gerçek etki sınırlı olabilir, doğrulanmadı).
- **Ziyaretçi herkese açık görevde rapor oluşturabilsin mi?** (şimdilik oluşturabiliyor; ders önceliği nedeniyle açık not, `docs/KARARLAR.md`).
- **ZAP** kurulsun mu? (isteğe bağlı otomatik tarama; Java var, Docker yok; denenmedi.) **Denenmeyen:** Excel dosyasının kötü amaçlı içeriği, yük / DoS.
- Ek türü izin listesi (png, jpg, gif, webp, mp4, webm, pdf, Office, zip, txt, csv) benim önerimdi; değiştirilebilir (`Backend/Common/FileTypePolicy.cs` + `Frontend/src/lib/attachmentFiles.ts`).

## Nasıl çalıştırılır / doğrulanır

- Testler: `cd Backend.Tests && dotnet test` (önce çalışan backend'i kapat; backend aç/kapa izni kalıcı, hafıza `feedback_backend_start_stop`). Frontend: `cd Frontend && npm run build` + `npm run lint`.
- **İzole güvenlik laboratuvarı** (boş DB, `localhost:5199`; gerçek `projetakip.db` kullanılmaz): `sh docs/guvenlik/kanit/lab_kur.sh` (başlık yorumlarında arayüz, kapatma ve giriş bilgisi var). Probe: `cd /tmp && python -I <repo>/docs/guvenlik/kanit/probeN_*.py`. Probe'lar `Backend/Uploads`'a küçük test dosyaları bırakır; işten sonra yalnız kendi oluşturduklarını sil (son N dakikada, küçük boyutlu).
- Tarayıcı denemesi: ekran görüntüsü yerine `find` / `read_page` tercih et; **görev detay sayfasında ekran görüntüsü aracı zaman aşımına uğruyor** (boş görevde bile; B-06'dan bağımsız, nedeni araştırılmadı, gerçek tarayıcıda sorun var mı bilinmiyor).

## Canlıya hazırlık (BEKLEMEDE; ders işi önce)

Gizli bilgi (user-secrets / ortam değişkeni) yapıldı. KVKK kodu yazıldı, **aydınlatma metni hukuki onay bekliyor**. SQLite → Postgres config anahtarı var, geçilmedi (bu ortamda Postgres / Docker yok); `appsettings.Production.json` Postgres seçer. Dockerfile var, hiç derlenip çalıştırılmadı. Yedek betiği var, zamanlama için gerçek sunucu gerek. Ters vekil arkasında IP için `ForwardedHeaders` eklenmeli (hız sınırı). Arayüz (React) için CSP yok (barındırma kararına bağlı). Hafıza: `ankara_sanayi_odasi_production_readiness`.

Bekleyen küçük işler: başlangıç > bitiş tarihi kontrolü yok (arayüzde tarihler elle, adım adım düzenlendiği için bilerek eklenmedi; eklenecekse önce arayüze bakılıp sorulur). Açık sorular: kurum nerede barındıracak, aydınlatma metnini kim onaylayacak, `Project Fazs.txt` fazları bitti mi.
