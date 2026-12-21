# TESLİM (hocaya gidecek paket) — iç not, hocaya GİTMEZ

Ders: COEN423, Option 3, bireysel. Teslim: **Week 13** (tarih geliştiricide); sunum Week 13 / 14, 7-10 dk. Teslim kanalı (e-posta / LMS / çıktı) **henüz bildirilmedi** ("will be communicated"): bildirilince buraya yaz.
Hocanın istediği: (1) Teknik rapor PDF, (2) Proje dosyaları: betikler, yapılandırma, kod, diyagramlar.

## Paket ne içerir (`kanit/paket_hazirla.py` üretir)

Kaynak: **yalnız git'in izlediği dosyalar** (312 dosya). `.gitignore` zaten dışarıda tutar: `Notes.txt`, `Project Fazs.txt`, `*.db` (gerçek veritabanı dahil), `Backend/Uploads/`, `Backend/backups/`, `bin/`, `obj/`, `node_modules/`, `dist/`, günlükler, `.claude/settings.local.json`.
Doğrulandı (21 Aralık 2026, `git ls-files` + `git grep`): izlenen dosyalarda gizli bilgi, `.env`, veritabanı, yedek, yükleme dosyası yok; `appsettings*.json` anahtar / parola içermiyor (`Jwt:Key` boş, üretimde ortam değişkeni); `Frontend/.env.example` yalnız örnek adres; kurum adı yalnız `CLAUDE.md`'de, kişisel e-posta yok.

| Girer | Neden |
|---|---|
| `Backend/`, `Backend.Tests/`, `Frontend/` (kaynak) | "Code" |
| `docs/guvenlik/kanit/` (probe / bench / lab / ZAP betikleri, çıktılar, ZAP raporu) | "Scripts, configuration" + önce/sonra kanıtı |
| `.github/dependabot.yml`, `Backend/Dockerfile`, `Backend/appsettings*.json` | "Configuration" |
| `Diagrams/` (rapordaki mimari ve risk şekilleri, SVG; hocanın "diyagramlar" isteği) | "Network diagrams" |
| `README.md` (şablon: `docs/guvenlik/teslim/PAKET_README.md`, İngilizce) | hocanın paketi nasıl doğrulayacağı |
| `Report.pdf` (`--report` ile) | teslim edilecek rapor |

| Girmez | Neden |
|---|---|
| `CLAUDE.md`, `DURUM.md`, `docs/KARARLAR.md` | iç çalışma belgeleri; kurum adı ve geliştirici bilgisi içerir |
| `docs/guvenlik/PLAN.md` | özel klasör yolunu içerir (ders PDF'inin yeri) |
| `docs/guvenlik/rapor/RAPOR.md` | Markdown taslağı; PDF teslim edilir |
| `BULGULAR.md`, `RISK_TABLOSU.md`, `OLCUMLER.md`, `MEKANIZMALAR.md` | **Türkçe** notlar; içerikleri İngilizce rapora girer. `--with-notes` ile eklenebilir (**karar: aşağıda**) |
| ZAP programı (`~/zap-tools`) | 110 MB, resmi sürümden indirilir; README bunu söylüyor |
| `.git` geçmişi | commit mesajlarında `Co-Authored-By` satırı var, geçmiş gerekmiyor |

## Deneme sonucu (21 Aralık 2026, paket geçici klasörde üretildi, Desktop'a yazılmadı)

304 dosya, yaklaşık 2 MB (sıkıştırılmış ~410 KB, e-posta için sorun değil); betiğin çıkış taraması temiz (kurum adı, kişisel e-posta, gizli bilgi benzeri metin yok). **Paketten** `dotnet test` 255/255, `npm ci` + `npm test` 14/14, `npm run build` hatasız, `npm audit` 0. Denemede rapor PDF'i yoktu (`--report` verilmedi). Taramanın bir kez yakaladığı şey: kök `.gitignore` özel not dosyalarının adlarını anıyordu; betik artık o bölümü paketten çıkarır.

## Verdiğin kararlar

- **Kurum adı raporda ve pakette YOK** ("bir kurum için başlayan görev takip sistemi"); 21 Aralık'ta onaylandı. Betik çıkışta pakette `Ankara Sanayi` aratır, bulursa hata verir.

## Senin vereceğin kararlar

1. **Türkçe notlar pakete girsin mi?** Öneri: **girmesin** (hoca İngilizce raporu okur; Türkçe ek karışıklık yapar). Girmesini istersen `--with-notes`; o zaman betik taramasının `Notes.txt` gibi dahili anmaları yakalayıp yakalamadığına bakılır.
2. **Teslim kanalı** (e-posta boyut sınırı olabilir; paket sıkıştırılınca küçük kalır, ölçüm aşağıda).
3. **Ekran görüntüleri ve diyagram:** rapor için `[TODO]` (mimari / güven sınırı diyagramı, arayüzde önce/sonra görüntüleri). Görev detay sayfasında ekran görüntüsü aracı takılıyor (DURUM.md); gerekirse sen alırsın.

## Komutlar (repo kökünden, Git Bash; hazır)

```
# 1) Ne girecek, ne dışlanacak (hiçbir şey yazmaz)
python -I docs/guvenlik/kanit/paket_hazirla.py --out "C:/Users/erdem/Desktop/COEN423_Proje_Teslim" --dry-run

# 1b) Rapor PDF'ini üret (Markdown -> HTML -> Chrome; araç proje dışında: ~/pdf-tools, 'npm install marked')
node docs/guvenlik/rapor/pdf_olustur.mjs docs/guvenlik/rapor/Report.pdf

# 2) Paketi üret (klasör boş / yok olmalı; rapor hazırsa --report ekle)
python -I docs/guvenlik/kanit/paket_hazirla.py --out "C:/Users/erdem/Desktop/COEN423_Proje_Teslim" --report docs/guvenlik/rapor/Report.pdf

# 3) Pakette doğrulama (temiz kopyada testlerin geçtiğini göstermek için; çalışan backend'i önce kapat)
cd "C:/Users/erdem/Desktop/COEN423_Proje_Teslim/Backend.Tests" && dotnet test
cd ../Frontend && npm install && npm test && npm run build && npm audit
```

## Teslimden önce kontrol listesi

- [ ] Backend `dotnet test` geçer (şu an 255), Frontend `npm test` (14), `npm run build`, `npm audit` 0
- [ ] `git status` temiz; paket **son commit'ten** üretildi (betik çalışma ağacından kopyalar: üretmeden önce commit et)
- [ ] Paket taraması "temiz" dedi; `Report.pdf` pakette; README'deki sayılar (255 / 14) güncel
- [ ] Raporda her bulgunun kanıt dosyası pakette mevcut (B-01…B-14 ↔ `kanit/`)
- [ ] Rapor: kapak tarihi girildi, kaynaklar (>= 5 akademik) doğrulandı, risk puanlarını geliştirici gözden geçirdi, [TODO]'lar kalmadı
- [ ] Paket temiz klasörde derleniyor (adım 3)
- [ ] Sunum: `docs/guvenlik/sunum/Presentation.pptx` hazır (10 slayt, ~9 dk, notlar yorum sütununda); PowerPoint'te aç, slayt 8'deki grafiği ve düzeni gözle kontrol et, prova yap (süre!). Demo için lab önceden kurulu (`lab_kur.sh`), yedek olarak kayıtlı çıktılar (`*_once` / `*_sonra`)

## Bilinen sınırlar (rapora da girer)

ZAP yalnız Admin jetonuyla; yük / DoS, bozuk Excel, derin ek taraması, HSTS gerçek HTTPS'te denenmedi; puanlar yazarın yargısı. Ayrıntı: `OLCUMLER.md`, `BULGULAR.md`.
