# RISK TABLOSU

Her bulgunun düzeltmeden **önceki** ve **sonraki** (kalan) riski. Bulgu ayrıntısı ve kanıt: `BULGULAR.md`.
**Puanlar benim (Claude) yargımdır;** ölçüm değil, geliştiriciyle gözden geçirilecek. Olasılık / etki 1-5 ölçeğinde elle verildi, "doğrulandı" yalnız bulgunun varlığı içindir (izole labda çalıştırıldı), puanı ölçülmüş yapmaz. Son güncelleme: 21 Aralık 2026.

## Ölçek

- **Olasılık (O):** 1 çok düşük (özel koşul + beceri) · 2 düşük · 3 orta (kimlikli kullanıcı veya ağ erişimi yeter) · 4 yüksek (kolay, bilinen yöntem) · 5 neredeyse kesin (kimliksiz, tek istek).
- **Etki (E):** 1 önemsiz (bilgi sızması yok) · 2 düşük (tek kullanıcı, geri alınabilir) · 3 orta (başkasının verisi / işlevi) · 4 yüksek (hesap ele geçirme, yetki aşımı) · 5 çok yüksek (tüm sistem / yönetici).
- **Puan = O × E.** Bantlar: **1-4 Düşük · 5-9 Orta · 10-16 Yüksek · 17-25 Kritik.**

## Tablo

| ID | Bulgu | Ders konusu | Önce O×E | Önce | Durum | Sonra O×E | Sonra | Kalan risk |
|---|---|---|---|---|---|---|---|---|
| B-01 | Açık kayıt + ilk kullanıcı Admin | Kırık kimlik doğrulama | 5×5 | 25 Kritik | Düzeltildi | 1×5 | 5 Orta | İlk Admin parolası yapılandırmadan gelir; kötü saklanırsa risk döner |
| B-02 | Kayıt girdisi doğrulanmıyor (parola "1", geçersiz e-posta) | Zayıf parola politikası | 4×3 | 12 Yüksek | Düzeltildi | 1×3 | 3 Düşük | Parola yalnız uzunluk kuralına bağlı; yaygın / sızmış parola listesi kontrolü yok |
| B-03 | Kaba kuvvet koruması yok | Kırık kimlik doğrulama | 4×4 | 16 Yüksek | Düzeltildi | 2×4 | 8 Orta | IP başına sınır: dağıtık saldırı geçer, NAT arkasındaki kullanıcılar birbirini etkiler; hesap kilidi bilerek yok |
| B-04 | Token iptal edilemiyor, rol token'dan okunuyor | Güvensiz oturum yönetimi | 3×4 | 12 Yüksek | Düzeltildi | 2×3 | 6 Orta | Token 7 gün geçerli; çalınan token parola değişimine / anonimleştirmeye kadar işler; eski `ver`'siz token'lar ilk parola değişimine dek geçerli |
| B-05 | Token URL sorgusunda kabul ediliyor | Güvensiz oturum yönetimi | 3×4 | 12 Yüksek | Düzeltildi | 1×4 | 4 Düşük | Token hâlâ `localStorage`'da: arayüzde XSS çıkarsa okunur (şu an XSS bulunamadı) |
| B-06 | Güvenlik başlıkları yok | Yanlış yapılandırma | 3×3 | 9 Orta | Düzeltildi (yalnız API) | 2×3 | 6 Orta | React arayüzünde CSP yok (barındırma kararı bekliyor); HSTS labda gözlenemedi |
| B-07 | Dosya yüklemede tür denetimi yok | Güvensiz dosya yükleme | 3×4 | 12 Yüksek | Düzeltildi | 2×3 | 6 Orta | Yalnız ilk bayt denetimi; zip içi ve derin içerik / virüs taraması yok; eski ekler olduğu gibi |
| B-08 | Zafiyetli bağımlılıklar | Bilinen zafiyetli bileşen | 3×4 | 12 Yüksek | Düzeltildi | 1×3 | 3 Düşük | `npm audit` 0 / NuGet temiz; `xlsx` kaldırıldı (yerine `read-excel-file` + `write-excel-file`). Yeni kütüphanelerin ileride açığı çıkabilir: Dependabot yapılandırıldı ama **push edilene dek etkisiz**; eski `.xls` içe aktarılamaz. İçe aktarmada sunucu boyut sınırı var (5.000 satır / 100 kolon / 2.000 karakter) |
| B-09 | Parola değiştirme akışı yok | Zayıf parola yönetimi | 3×3 | 9 Orta | Düzeltildi | 1×3 | 3 Düşük | — |
| B-10 | Ziyaretçi herkese açık görevde not yazabiliyor | Bozuk erişim denetimi | 3×2 | 6 Orta | Düzeltildi | 1×2 | 2 Düşük | **Açık karar:** Ziyaretçi rapor oluşturabiliyor (`POST /tasks/{id}/reports`); salt-okur sayılırsa kapatılır |
| B-11 | 400 yanıtı iç sınıf adı sızdırıyor | Bilgi sızması | 3×1 | 3 Düşük | Düzeltildi | 1×1 | 1 Düşük | — |
| B-12 | Uzun uzantı 500 hatası veriyor | Girdi doğrulama | 3×2 | 6 Orta | Düzeltildi | 1×2 | 2 Düşük | — |
| B-13 | Eşzamanlı güncelleme + silme 500 veriyor (ZAP) | Hata yönetimi | 3×1 | 3 Düşük | Düzeltildi | 1×1 | 1 Düşük | Yalnız bu istisna türü eşlendi |
| B-14 | `swagger.json` güvenlik başlıksız (ZAP) | Yanlış yapılandırma | 2×1 | 2 Düşük | Düzeltildi | 1×1 | 1 Düşük | Swagger yalnız geliştirmede açık |

## Toplam etki (puan toplamı; yalnız göstergedir)

Önce: 25+12+16+12+12+9+12+12+9+6+3+6+3+2 = **139**. Sonra: 5+3+8+6+4+6+6+3+3+2+1+2+1+1 = **51**. Yaklaşık %63 azalma. (B-13 ve B-14 ZAP taramasında, diğer düzeltmelerden sonra çıktı; "önce" puanları o andaki durum içindir.) Bu, benim puanlarımın toplamıdır; olasılık / etki tahminleri değiştikçe oynar, ölçülmüş bir risk azalması değildir. Ölçülmüş olanlar: önce/sonra probları (`kanit/probe*`) ve B-04 gecikme ölçümü (`BULGULAR.md`).

## Savunmanın tuttuğu yerler (test edildi, bulgu çıkmadı)

Puanlanmaz; raporda "çalışan kontroller" olarak geçer. Kanıt: `BULGULAR.md` "Çürütülenler".

- **SQL enjeksiyonu:** arama alanlarında `' OR 1=1--` ve `DROP TABLE` denendi, tablo duruyor (EF Core parametreli sorgu).
- **Depolanmış XSS:** yük ham saklanıyor ama JSON + `nosniff` ile dönüyor, arayüzde düz metin; `innerHTML` yok.
- **Yatay yetki / IDOR:** özel görevin 18 ucu ve ek indirme yetkisizlere 403/404; admin uçları düz kullanıcıya 403.
- **Dosya adı / yol geçişi:** diskteki ad GUID, indirme adı doğru kodlanıyor.
- **Parola saklama:** BCrypt (kod okuması; kırma denemesi yapılmadı).

## Denenmedi (raporda açıkça "sınır" olarak yazılır)

Gerçek bozuk / kötü amaçlı Excel dosyasıyla zorlama (yalnız formül gibi görünen bir metin denendi, düz metin geldi), ZAP'ın farklı rollerle taraması (yalnız Admin jetonuyla koşuldu; ZAP sonucu: `OLCUMLER.md`), gerçek yük / DoS, arayüzde CSP, HSTS'in gerçek HTTPS'te gözlemi, BCrypt maliyet ayarının incelenmesi.
