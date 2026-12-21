# KARARLAR

Geliştiricinin kararları ve nedenleri; yeni karar en üste. Karar alındığı mesajda yazılır.

## 21 Aralık 2026

- **Açık soru (cevap beklemiyor, not):** Ziyaretçi herkese açık görevde rapor oluşturabilsin mi? Şimdilik oluşturabiliyor (B-10 notu). Proje şu an geliştirilmiyor, derslere göre çevriliyor; karar gerekirse sonra.
- **B-05, B-07, B-08 UYGULANDI** (önce "raporda yalnız anlatılsın" denmişti; geliştirici sonra "proje ilerde ciddi boyuta gelebilir, uygulayalım" dedi). Ek türü izin listesi: png, jpg/jpeg, gif, webp, mp4, webm, pdf, doc/xls/ppt, docx/xlsx/pptx, zip, txt, csv (bu liste benim önerimdi, değiştirilebilir). `xlsx` kütüphanesi: SheetJS CDN paketi yerine kütüphane değiştirildi (`read-excel-file` + `write-excel-file`), çünkü CDN paketi `npm audit` ile izlenemez; geliştirici "projede açık risk kalmasın" dedi (21 Aralık). Bedeli: eski `.xls` içe aktarılamaz. Aynı gün "hepsini yap" denerek eklendi: sunucu tarafı içe aktarma boyut sınırı, Vitest (geliştirme bağımlılığı), Dependabot yapılandırması ve OWASP ZAP (proje dışına `C:\Users\erdem\zap-tools\`, resmi GitHub sürümü, özet değeri doğrulandı).
- **Dil seçeneği (İngilizce) güvenlik işi bittikten sonra** (geliştirici, 21 Aralık): şimdi değil.
- **Öncelik sırası (geliştirici, 21 Aralık):** (1) İngilizce dil seçeneği, (2) güvenlik raporu + risk tablosu + sunum.

- **Token iptali (B-04):** sürüm numarası + her istekte veritabanı denetimi seçildi (kara liste ya da kısa token ömrü + yenileme yerine: ek altyapı gerektirmez). Rol artık veritabanından okunur, rol değişikliği çıkış yaptırmadan anında etki eder. Bedel istek başına bir ek sorgu (+≈0,3 ms, bkz. BULGULAR). Migration üretildi ama **gerçek veritabanına uygulanmadı**: `cd Backend && dotnet ef database update` çalıştırılmadan backend giriş isteklerinde hata verir.

- **Güvenlik düzeltmeleri ana dalda** (ayrı `security-lab` dalı yok; bulgular yeterli).
- **Kayıt (B-01):** herkese açık kayıt kaldırıldı; hesabı Admin açar ve ilk parolayı kişiye iletir (kurumsal kullanım, e-posta / doğrulama altyapısı gerekmesin). İlk Admin yapılandırmadan. Parola ≥ 10 karakter (en çok 72 bayt: BCrypt sınırı); giriş ucuna IP başına dakikada 10 deneme; hesap kilidi bilerek yok.

- **Canlıya çıkış şimdilik yok.** Proje iki ders için hazırlanıyor; canlı / satış ihtimali sonra düşünülür. `CLAUDE.md` ve hafızadaki "production readiness" sırası (Postgres, dağıtım, yedek zamanlama) **beklemede**; ders işi önce.
- **Design Engineering Project:** hoca projeyi zaten beğendi, ek iş yok. Tek eksik: **İngilizce dil seçeneği** (arayüze).
- **COEN423 Security of Computer Systems & Networks:** **Option 3 (Web Application Security Analysis)**, **bireysel**. Teslim tarihini geliştirici takip ediyor. Gereksinimler: `docs/guvenlik/PLAN.md`.
- **Dosya düzeni ilkesi:** her bilginin tek evi var; dosya yalnızca ilk kaydı olunca açılır (boş iskelet yok); yeni konu çıkarsa `docs/<konu>/` o zaman açılır. Harita: `CLAUDE.md` "Kayıt haritası".
- Oturum kayıtları (`~/.claude/projects/...jsonl`) Claude Code'un kendi işi; bu projede arama aracı kurulmaz (7 MB).
- **Teslim paketi (21 Aralık 2026):** kurum adı raporda ve hocaya giden pakette **yer almaz** ("bir kurum için başlayan görev takip sistemi"); geliştirici onayladı. Paket yalnız git'in izlediği dosyalardan, iç çalışma belgeleri dışlanarak kurulur; Türkçe bulgu / risk notlarının pakete girip girmeyeceği geliştirici kararı bekliyor (öneri: girmesin). Ayrıntı: `docs/guvenlik/TESLIM.md`.
