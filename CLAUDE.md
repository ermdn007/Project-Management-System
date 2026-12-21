# CLAUDE.md

Ortak çalışma biçimi global `~/.claude/CLAUDE.md`'de; burada tekrarlanmaz. Her oturumun başında **`DURUM.md`** okunur
(nerede kaldık, sıradaki iş). Geçmiş kararların nedeni: `docs/KARARLAR.md`. **Şimdiki odak: COEN423 güvenlik projesi (Option 3) + İngilizce dil seçeneği; canlıya çıkış ertelendi** (bkz. KARARLAR).

## Proje

Ankara Sanayi Odası için görev / proje takip sistemi (öğrenme projesi olarak başladı; şimdi iki üniversite dersi için kullanılıyor, canlıya çıkış ileride düşünülecek; satış ihtimali var). Kurum adı / markası koda gömülmez, config'e konur.
**Geliştirici frontend'de yeni:** frontend ve backend kavramları yapılırken kısaca açıklanır, sessizce uygulanmaz.

- **Backend:** ASP.NET Core (net9.0), EF Core, JWT + BCrypt. Veritabanı şu an SQLite; `Database:Provider=Postgres` anahtarı hazır ama devreye alınmadı.
- **Frontend:** React 19 + TypeScript + Vite + Tailwind 4 (`Frontend/`).
- **Testler:** `Backend.Tests/` (xUnit, sln yok; kendi klasöründen koşar).

## Yapı

- `Backend/Modules/<Modül>/` — her modül kendi controller / service / model / Dtos dosyasıyla (ActivityLog, Auth, CustomTable, Notifications, Reports, RoutineWorkLog, Tags, TaskNotes, Tasks, Trash, Users). Yeni özellik mevcut modüle ya da yeni modül klasörüne; çapraz ortak kod `Backend/Common/`.
- `Backend/Data/AppDbContext.cs` + `Backend/Migrations/` — şema değişikliği = yeni migration.
- `Frontend/src/features/<modül>/` (bileşen + api) ve `Frontend/src/pages/` (sayfalar); API istemcisi `Frontend/src/lib/api.ts` (baseURL şu an sabit `http://localhost:5132`, canlıya çıkarken config'e alınmalı).

## Komutlar

| İş | Komut |
|---|---|
| Backend çalıştır | `cd Backend && dotnet run` (http://localhost:5132, https 7207) |
| Frontend çalıştır | `cd Frontend && npm run dev` (http://localhost:5173) |
| Sunucuları kapat | `Get-NetTCPConnection -LocalPort 5173,5132,7207 -State Listen \| % { Stop-Process -Id $_.OwningProcess -Force }` (PowerShell) |
| Backend testleri | `cd Backend.Tests && dotnet test` (258 test; son koşu geçti). **Önce çalışan backend'i kapat** (`Backend.dll` kilitli kalır, derleme düşer) |
| Frontend derleme + tip | `cd Frontend && npm run build` |
| Frontend testleri | `cd Frontend && npm test` (Vitest, 171 test; çeviri dosyaları, `apiError.ts`, `serverMessages.ts` ve `spreadsheetFiles.ts` kapsanıyor) |
| ZAP taraması (yalnız izole lab) | `sh docs/guvenlik/kanit/lab_kur.sh` sonra `sh docs/guvenlik/kanit/zap_calistir.sh` (ZAP `C:\Users\erdem\zap-tools\`; bkz. `docs/guvenlik/OLCUMLER.md`) |
| Frontend lint | `cd Frontend && npm run lint` (oxlint) |
| Yedek | `Backend/scripts/backup-database.ps1` |
| Migration | `cd Backend && dotnet ef migrations add <Ad>` |

## İş bitti mi (doğrulama yolu)

- Backend değişti → `dotnet test` geçer; yeni davranış için test eklenir (test kapsamı: Auth, Users'ın bir kısmı, Tasks; CustomTable, RoutineWorkLog, Reports, TaskNotes, Tags, Trash test edilmedi).
- Frontend değişti → `npm run build` hatasız; arayüz değişikliği tarayıcıda gerçekten denenir (sadece derleme "çalışıyor" demek değil).
- Şema değişti → migration üretildi ve uygulama açılışta hata vermiyor.

## Kurallar

- **Commit izni kalıcı (21 Aralık 2026):** iş bitip testler geçince sormadan commit atılır; bir commit = bir mantıklı iş, dosya dosya `git add`, mesaj `feat(kapsam): ...` / `test:` / `fix:` / `docs:` / `chore:` biçiminde. **Push yalnızca geliştirici isteyince.** Testler kırıksa commit atılmaz.
- **Görev tarihlerine (startDate/endDate) sormadan dokunma;** garip görünen değer büyük olasılıkla geliştiricinin kendi elle düzenlemesidir (hafıza `feedback_no_touch_task_dates`).
- **Gizli bilgi git'e girmez:** JWT anahtarı `dotnet user-secrets`'ta (dev) ya da ortam değişkeninde (`Jwt__Key`, `ConnectionStrings__Default`; prod). `appsettings*.json`'a gerçek anahtar / şifre yazılmaz. `Notes.txt` ve `Project Fazs.txt` geliştiricinin özel notları (test girişleri var): `.gitignore`'da, commit'e alınmaz, içeriği başka yere kopyalanmaz.
- **ActivityLog kalıcı denetim kaydıdır;** KVKK için süre sonu eklenmez (kişisel veri anonimleştirmeyle temizlenir).
- **Postgres'e geçiş:** SQLite ve Postgres migration'ları aynı klasörde birlikte tutulmaz (snapshot bozulur); geçişte Postgres'e özel yeni migration seti üretilir.
- Üretim hazırlık sırası (beklemede, ders işi önce): hafıza `ankara-sanayi-odasi-production-readiness`; güncel durum `DURUM.md`.
- Kod yazmadan önce modülde benzeri var mı bak (kalıp, yardımcı); varsa onu kullan.

## Kayıt haritası: her bilginin TEK evi; öbür yerler yalnız işaret eder

Karar / bulgu / ölçüm **çıktığı mesajda** evine yazılır. **Dosya yalnızca ilk kaydı olunca açılır** (boş iskelet yok); uymayan yeni bir konu çıkarsa `docs/<konu>/` o zaman açılır ve bu tabloya satır eklenir.

| Bilgi | Evi | Durum |
|---|---|---|
| Nerede kaldık, sıradaki ilk adım | `DURUM.md` (yalnız güncel; biten iş git geçmişinde) | var |
| Geliştirici kararı + nedeni | `docs/KARARLAR.md` | var |
| Ders gereksinimi, rubrik | `docs/guvenlik/PLAN.md` | var |
| Rapor taslağı (İngilizce, bölüm bölüm; veri kaynağı notları yorum satırında) | `docs/guvenlik/rapor/RAPOR.md` | var (iskelet) |
| Sunum (PowerPoint, 10 slayt, konuşma notlu; üretici betik) | `docs/guvenlik/sunum/sunum_olustur.js` → `Presentation.pptx` (git'e girmez, yeniden üretilir) | var |
| Hocaya gidecek paket: içerik / dışlama, komutlar, kontrol listesi, açık kararlar | `docs/guvenlik/TESLIM.md` (+ `kanit/paket_hazirla.py`, `teslim/PAKET_README.md`) | var |
| Zafiyet / bulgu kaydı (B-01…: ne, nerede, risk, durum) | `docs/guvenlik/BULGULAR.md` | ilk bulguyla açılır |
| Risk tablosu (olasılık × etki) | `docs/guvenlik/RISK_TABLOSU.md` | bulgular oturunca |
| Önce/sonra ölçümü, ZAP / test özeti (tarih + commit; tekrarda üzerine yaz) | `docs/guvenlik/OLCUMLER.md` | var |
| Okunan kaynak / makale (doğrulandı mı) | `docs/guvenlik/KAYNAKLAR.md` | var |
| Ham çıktı, ekran görüntüsü (rapora girecek kanıt) | `docs/guvenlik/kanit/` | ilk kanıtla açılır |
| Güvenlik mekanizmaları: ne var, nerede, neye dokunulmaz (kod yazmadan / değiştirmeden önce oku) | `docs/guvenlik/MEKANIZMALAR.md` | var |
| Dil seçeneği (i18n) notları | `docs/dil/` | gerekirse |
| Çalışma biçimi sözü, geliştirici bilgisi | hafıza (feedback / user) | var |

**Auth, yetki, dosya yükleme, token ya da başlıklara dokunan her değişiklikten önce `docs/guvenlik/MEKANIZMALAR.md` okunur** (rol token'dan değil veritabanından alınır, ek türü izin listesiyle sınırlıdır, herkese açık kayıt yoktur vb. kurallar orada).

Oturum başında: `DURUM.md` oku; konu açılırsa yalnızca ilgili dosyayı. Kararlar ve bulgular DURUM.md'ye kopyalanmaz, işaret edilir.
