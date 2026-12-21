# BULGULAR

Zafiyet kaydı. Her satırın durumu: **doğrulandı** (izole lab örneğinde çalıştırılıp görüldü), **kod okuması** (koddan çıkarıldı, çalıştırılmadı), **çürütüldü**.
Kanıt: `kanit/probe1_dogrulama.py` + `kanit/probe1_cikti.txt` (21 Aralık 2026, commit 3f50ad9 sonrası, localhost:5199, boş veritabanı).
Puanlama (olasılık × etki) risk tablosu açılınca oraya girer; buradaki "etki" ilk izlenimdir.

## Doğrulananlar

- **B-01 Açık kayıt + ilk kullanıcı Admin.** `/api/auth/register` kimliksiz çağrılıyor; ilk kayıt `Admin`, sonrakiler `CalismaYetkisi`. Boş kurulumda ilk gelen yöneticiyi ele geçirir; sonrasında herkes hesap açabilir. (AuthService.RegisterAsync)
- **B-02 Kayıt girdisi doğrulanmıyor.** Parola `"1"`, e-posta `"notanemail"`, boşluktan ibaret ad/soyad: üçü de 200 ile kabul edildi.
- **B-03 Kaba kuvvet koruması yok.** Aynı hesaba 60 yanlış parola: 60 × 401, hız sınırı / gecikme / kilit yok; doğru parola sonra yine girdi.
- **B-04 Token iptal edilemiyor.** Admin kullanıcıyı anonimleştirdi; kullanıcının eski token'ı `/api/users/me` için hâlâ 200 verdi (yeni giriş 401). Rol yetkisi her istekte veritabanından değil token içindeki `role` claim'inden okunuyor (`CurrentUserService`), süre 7 gün, `iat` claim'i yok. Rol değişikliğinin de süre dolana dek yansımayacağı **kod okumasından** çıkıyor, ayrıca denenmedi.
- **B-05 Token URL sorgusunda kabul ediliyor.** `.../attachments/.../download?access_token=<jwt>` başlıksız 200 verdi (URL günlüklere / geçmişe düşer). Token ayrıca tarayıcıda `localStorage`'da (kod okuması; XSS ön koşulu gösterilmedi).
- **B-06 Güvenlik başlıkları yok.** Yanıtta yalnızca `Server: Kestrel`; CSP, `X-Content-Type-Options`, HSTS, `X-Frame-Options` yok.
- **B-07 Dosya yüklemede tür denetimi yok.** `secret.html` (`text/html`, içinde `<script>`) kabul edildi; `ContentType` istemciden alınıp saklanıyor. Hafifletici: indirme `Content-Disposition: attachment` ile veriliyor, tarayıcıda doğrudan çalışmaz.
- **B-08 Zafiyetli bağımlılıklar.** `npm audit`: 7 uyarı (1 kritik: `vite`; 5 yüksek: `axios`, `follow-redirects`, `react-router`, `source-map-js`, `xlsx`; 1 orta: `react-router-dom`). `xlsx` için düzeltme yok ve `CustomTableEditor.tsx` içinde kullanılıyor (Excel içe aktarma). NuGet: geçişli `SQLitePCLRaw.lib.e_sqlite3 2.1.10` (yüksek). Kullanılabilirlik / gerçek etki **doğrulanmadı** (`vite` büyük olasılıkla yalnız geliştirme sunucusunu ilgilendirir; varsayım).

## Çürütülenler (iyi haber, raporda "savunma çalışıyor" olarak kullanılır)

- **IDOR adayı (özel görevin ek dosyası):** yetkisiz kullanıcı özel görevi okuyamadı (404) ve ek indirmeyi deneyince 403 aldı; yanlış görev/not ID'siyle gerçek ek ID'si de 403. İlk tahmin yanlıştı.
- **Admin uçları:** düz kullanıcı `permissions`, `export`, `anonymize` çağrılarında 403.

## Henüz denenmedi

- XSS (not / görev metni; React kaçışlıyor, `innerHTML` yok), Excel içe aktarmada formül / CSV enjeksiyonu, ZAP otomatik taraması (ZAP kurulu değil), yatay yetki (başka kullanıcının notunu düzenleme), genel (özel olmayan) görev görünürlüğü, hata yanıtlarında bilgi sızması.
