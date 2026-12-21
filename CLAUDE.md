# CLAUDE.md

Ortak çalışma biçimi global `~/.claude/CLAUDE.md`'de; burada tekrarlanmaz. Her oturumun başında **`DURUM.md`** okunur
(nerede kaldık, sıradaki iş). Geçmiş kararların nedeni: `docs/KARARLAR.md` (gerektikçe).

## Proje

Ankara Sanayi Odası için görev / proje takip sistemi (öğrenme projesi olarak başladı, canlıya hazırlık hedefi var; ileride
başka kurumlara satış ihtimali). Kurum adı / markası koda gömülmez, config'e konur.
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
| Backend testleri | `cd Backend.Tests && dotnet test` (78 test; son koşu geçti). **Önce çalışan backend'i kapat** (`Backend.dll` kilitli kalır, derleme düşer) |
| Frontend derleme + tip | `cd Frontend && npm run build` |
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
- Üretim hazırlık sırası ve durumu: hafıza `ankara-sanayi-odasi-production-readiness`; güncel durum `DURUM.md`.
- Kod yazmadan önce modülde benzeri var mı bak (kalıp, yardımcı); varsa onu kullan.
