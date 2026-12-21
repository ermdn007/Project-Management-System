# Güvenlik projesi planı (COEN423, Option 3)

Kaynak (hocanın PDF'i, repoya kopyalanmadı): `C:\Users\erdem\OneDrive\Desktop\University\IV\Security of Computer Systems & Networks\Information and Network Security Project.pdf`

## Ne isteniyor (Option 3)
Basit bir web uygulaması geliştir / kullan, zafiyetleri bul, **laboratuvar ortamında** yaygın saldırıları göster (SQLi, XSS, bozuk kimlik doğrulama, zayıf parola saklama, güvensiz oturum). Her biri için: saldırı nasıl çalışır, güvenli gösterim, güvenli kodlama çözümü.
Uygulamada gösterilecek: araçlar, saldırı simülasyonu, güvenlik uygulaması, **önce/sonra karşılaştırması**, riskin ne kadar azaldığı.
Kural: yetkisiz gerçek ağ taraması yok; yalnızca kendi uygulamamız, yerelde.

## Teslim
- Teknik rapor (PDF, İngilizce): kapak (ders kodu/adı, proje adı, ad, numara, hoca, tarih), giriş, arka plan, problem, hedefler, literatür (**en az 5 akademik kaynak**, APA/IEEE), metodoloji (araçlar, ortam, yaklaşım), sistem tanımı, tehdit analizi, zafiyet analizi, **risk tablosu**, uygulama/gösterim, sonuçlar, öneriler, sınırlar, sonuç, kaynakça.
- Proje dosyaları: betikler, yapılandırma, kod, diyagramlar.
- Sunum: 7-10 dk (problem, tehdit, gösterim, çözüm, bulgular).

## Rubrik
Problem anlayışı 10 · Teknik derinlik 20 · Tehdit/risk analizi 20 · Uygulama/gösterim 20 · Belge kalitesi 15 · Araştırma/kaynak 5 · Sunum 10.

## Yol haritası
1. Kod okuma + yerel tarama (ZAP, elle testler) → bulgular
2. Risk tablosu, düzeltme, önce/sonra ölçümü
3. Rapor + sunum

Durum: DURUM.md. Bulgu / ölçüm / kaynak dosyaları ilk kayıtla açılır (bkz. CLAUDE.md "Kayıt haritası").
