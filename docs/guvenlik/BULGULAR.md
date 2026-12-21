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

- **B-09 (yeni, kod okuması).** Kullanıcı kendi parolasını değiştiremiyor: backend'de ve arayüzde parola değiştirme akışı yok. B-01 çözümünde hesabı Admin açıp ilk parolayı kişiye ilettiği için Admin o kişinin parolasını bilir ve kişi bunu değiştiremez. Yönetici-bilinen kalıcı parola, denetim izi (kim ne yaptı) güvenilirliğini zayıflatır.

## Düzeltme durumu (21 Aralık 2026)

- **B-02:** düzeltildi ve commitlendi (`626f100`); `AccountInputValidator`, 11 yeni test. Lab: 4 geçersiz girdi → 400.
- **B-03:** `login` ucuna IP başına dakikada 10 deneme (`RateLimit:LoginPerMinute`); lab: 60 yanlış denemede 8 × 401 sonra 52 × 429, doğru parola da sınır doluyken 429. Otomatik test yok (projede entegrasyon testi altyapısı yok), kanıt lab ölçümü. **Sınırı:** aynı IP'yi paylaşan (NAT / vekil) kullanıcılar birbirini etkiler; hesap bazlı kilit bilerek eklenmedi (başkasının hesabını kilitleme riski).
- **B-01:** herkese açık `/api/auth/register` kaldırıldı (lab: 404); hesabı yalnız Admin açar (`POST /api/users`: Admin dışı 403, token yok 401, Admin rolü verilemez 400, tekrar e-posta 409); ilk Admin `Bootstrap:AdminEmail/AdminPassword` yapılandırmasından, yalnız boş veritabanında. 10 yeni test. Arayüz: kayıt sayfası silindi, Yönetim sayfasına "Kullanıcı ekle" formu eklendi; **tarayıcıda denendi** (lab, 21 Aralık): `/register` girişe yönleniyor, çift e-posta uyarısı, backend doğrulama mesajı (`a@b`), başarılı oluşturma + liste güncellenmesi, yeni hesapla giriş, yönetici olmayanda Yönetim menüsü yok ve `/admin` ana sayfaya dönüyor.
- **B-09:** düzeltildi. `PUT /api/users/me/password` (mevcut parola doğrulanır; yeni parola ≥ 10 karakter ve eskisinden farklı; yanlış mevcut parola 400, `login` hız sınırını paylaşır) + Profil sayfasında "Parolayı Değiştir" kartı. 7 yeni test (207 toplam), lab probu (`probe3_*`) ve tarayıcı: başarı, yanlış mevcut parola ve 429 mesajları göründü. **Açık kalan:** parola değişince eski token'lar geçerli kalır (B-04).
- **B-04:** düzeltildi. `User.TokenVersion` (migration `AddUserTokenVersion`) token'a `ver` claim'i olarak yazılır; her istekte `TokenRevocation` token'ı veritabanıyla karşılaştırır (kullanıcı yok / anonimleştirilmiş / sürüm eski → 401) ve **rolü token'dan değil veritabanından** alır. Parola değişince sürüm artar. **Önce** (`kanit/probe4_once_cikti.txt`): rolü TamYetki→Ziyaretci düşürülen kullanıcının eski token'ı görev oluşturdu (200), parola değişimi ve anonimleştirme sonrası eski token geçerliydi (200, 200). **Sonra** (`probe4_sonra_cikti.txt`): 403, 401, 401. Yan etkiler giderildi: parola değiştiren kişiye taze token döner (oturumu düşmesin; `PUT .../me/password` artık 204 değil 200 + token), arayüz 401'de oturumu temizleyip girişe yönlendirir. 7 yeni test (214 toplam). Tarayıcıda: parola değişiminden sonra oturum sürdü, başka yerden parola değişince oturum girişe düştü. **Sınır:** token hâlâ 7 gün geçerli (kısaltılmadı); eski, `ver` claim'i olmayan token'lar ilk parola değişimine kadar sürüm 0 sayılıp geçerli kalır.
- **B-04 gecikme ölçümü** (`kanit/bench_*`; kimlikli `GET /api/users/me`, 1500 istek, tek bağlantı, yerel SQLite, boş veritabanı): ortalama **1,25 → 1,56 ms** (+0,31 ms), medyan 1,30 → 1,65 ms, p95 1,71 → 2,09 ms. Dikkat: aynı koşu içinde turlar arası medyan 0,84-1,81 ms oynuyor; fark bu gürültünün büyüklüğünde, yani **gösterge olarak** okunmalı (her durum için tek koşu). Gerçek yük / Postgres / ağ gecikmesi altında ölçülmedi.
- Kanıt: `kanit/probe2_duzeltme_sonrasi.py` + `kanit/probe2_cikti.txt`; `kanit/probe3_parola_degistirme.py` + `kanit/probe3_cikti.txt`.

## Çürütülenler (iyi haber, raporda "savunma çalışıyor" olarak kullanılır)

- **IDOR adayı (özel görevin ek dosyası):** yetkisiz kullanıcı özel görevi okuyamadı (404) ve ek indirmeyi deneyince 403 aldı; yanlış görev/not ID'siyle gerçek ek ID'si de 403. İlk tahmin yanlıştı.
- **Admin uçları:** düz kullanıcı `permissions`, `export`, `anonymize` çağrılarında 403.

## Henüz denenmedi

- XSS (not / görev metni; React kaçışlıyor, `innerHTML` yok), Excel içe aktarmada formül / CSV enjeksiyonu, ZAP otomatik taraması (ZAP kurulu değil), yatay yetki (başka kullanıcının notunu düzenleme), genel (özel olmayan) görev görünürlüğü, hata yanıtlarında bilgi sızması.
