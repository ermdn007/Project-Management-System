# OLCUMLER

Önce/sonra ölçümü ve tarama özetleri. Her ölçüm tarih + commit ile; tekrar koşulunca üzerine yazılır. Ham çıktı: `kanit/`.

## OWASP ZAP aktif tarama (21 Aralık 2026)

- **Ne:** ZAP 2.17.1 (resmi GitHub sürümü, taşınabilir `Core.zip`, SHA-256 GitHub'ın bildirdiğiyle birebir; `automation`, `openapi`, `replacer` eklentileri ZAP'ın kendi deposundan) otomasyon planıyla koşuldu: Swagger belgesinden 96 adres içe aktarıldı, sonra aktif tarama. **Yalnız izole lab** (`localhost:5199`, boş veritabanı, Admin jetonuyla). Plan: `kanit/zap_plan.yaml`, çalıştırma: `kanit/zap_calistir.sh`, rapor: `kanit/zap_cikti/zap_rapor.{json,html}`.
- **Kod sürümü:** commit `253c775` (rapor `dd1ce2a`).
- **Hacim** (lab günlüğünden sayıldı): **48.437 istek**, yaklaşık 11 sn. Yanıtlar: 404 → 34.608, 400 → 8.779, 405 → 1.420, 200 → 1.403, 429 → 817 (giriş hız sınırı devrede), 204 → 108, 415 → 64, 301 → 54, **409 → 1, 500 → 0**.
- **Sonuç: 3 uyarı** (1 düşük, 2 bilgi). Hiçbiri yüksek / orta değil; aktif tarama kurallarının kapsadığı SQL enjeksiyonu, yansıyan XSS, yol geçişi ve komut enjeksiyonu sınıflarında bulgu çıkmadı (her kuralın gerçekten koşup koşmadığı raporda ayrı görünmüyor).

| ZAP uyarısı | Düzey | Değerlendirme (benim yorumum) |
|---|---|---|
| Cross Site Scripting Weakness (Persistent in JSON Response) | Düşük (güven: düşük) | `GET /api/statuses` ZAP'ın durum adı olarak sakladığı `<script>alert(1);</script>` metnini ham döndürüyor. Yanıt `application/json` + `nosniff` + `CSP: default-src 'none'`: tarayıcı bunu betik olarak çalıştırmaz; arayüzde React metni kaçışlıyor (`innerHTML` yok, bkz. B-06 / çürütülenler). **Kabul edildi, kod değişmedi.** Giriş doğrulaması (durum adına karakter kısıtı) savunma derinliği olurdu; yapılmadı. |
| Information Disclosure - Sensitive Information in URL | Bilgi | Uyarıyı `activity-log` sorgusundaki `userId` parametre **adı** tetikledi; değer gizli bilgi değil (sayısal kimlik). Yanlış pozitif sayıyorum. |
| User Agent Fuzzer | Bilgi | Farklı `User-Agent` değerleriyle yanıt farkı denemesi; bilgi amaçlı, risk değil. |

### Tarama sırasında bulunan ve düzeltilenler (rapor "önce/sonra" örneği)

- **B-13 (500 → 409):** ZAP aynı durum kaydına eşzamanlı `PUT` + `DELETE` gönderince `DbUpdateConcurrencyException` işlenmeden **500** döndü (önceki koşuda 1 adet). Düzeltme: genel hata işleyicide 409 + Türkçe mesaj (`ApiErrorMapper`, 3 yeni test). **Sonra:** aynı istek akışında 500 = 0, 409 = 1.
- **B-14 (`swagger.json` başlıksız):** `X-Content-Type-Options` eksikti, çünkü Swagger güvenlik ara katmanından önce kayıtlıydı (yalnız geliştirmede açık). Ara katman öne alındı; **sonra:** uyarı raporda yok, `curl` ile başlık görüldü.

### Dürüstlük notları (neyi ölçmedi / neyi atlattı)

- **İlk iki koşu geçersizdi:** Jeton başlığı eklenmedi (otomasyon planındaki `replacer` işi ortam değişkenini açmadı; ZAP ayarları `~/ZAP/config.xml`'e kalıcı yazıldığı için eski, yanlış kurallar yenisinin üstüne yazdı). O koşularda 21.007 API isteğinin **tamamı 401** aldı (tüm korunan uçlar kimliksiz reddedildi: yetki kapısının tuttuğuna iyi bir kanıt), ama korunan uçlar taranmadı. Düzeltme: jeton `-config` ile veriliyor ve betik eski "lab" kurallarını koşu öncesi / sonrası siliyor. Bu iki koşunun ham çıktısı **saklanmadı**; sayılar o gün lab günlüğünden okundu.
- Tarama **Admin** jetonuyla yapıldı; farklı rollerle (Çalışma Yetkisi, Ziyaretçi) ayrı tarama yapılmadı (rol bazlı yetki sınamaları elle yazılmış `probe6` ile yapıldı).
- 11 sn ve 96 adres, ZAP'ın OpenAPI'den çıkardığı **örnek değerlerle** sınırlı bir kapsamdır; derin iş akışları (ek yükleme içeriği, Excel içe aktarma) tarama kapsamı dışındadır.
- Aktif tarama lab veritabanını kirletti (durum adları, görevler); lab her kurulumda sıfırlanır.
- ZAP kurulumu proje **dışında**: `C:\Users\erdem\zap-tools\` (arşiv + açılmış klasör), ayarlar `C:\Users\erdem\ZAP\`.
