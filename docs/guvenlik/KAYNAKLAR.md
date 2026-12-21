# KAYNAKLAR

Rapor için aday kaynaklar (21 Aralık 2026). **Durum: "bulundu"** = web aramasında var olduğu ve künyesi (yazar / yer / yıl) bir arama özetiyle görüldü; **"doğrulandı"** = geliştirici bağlantıyı açıp makalenin var olduğunu ve konuya uyduğunu kontrol etti (henüz hiçbiri doğrulanmadı). Ben tam metinleri okumadım; aşağıdaki "neyi destekler" sütunu yalnız özetlerden / arama sonuçlarından çıkarıldı. Rapora, makalenin söylediğinden fazlası atfedilmez.

Hocanın şartı: **en az 5 akademik kaynak** (APA veya IEEE). Aşağıda 8 akademik aday var; kaynakçaya 6-8 tanesi girmesi yeter. Her biri raporda bir yerde **gerçekten atıf alacak** şekilde (bölüm 4 literatür ya da ilgili bulgu bölümü) kullanılır; süs kaynak konmaz.

## Akademik adaylar

| # | Künye (IEEE taslağı) | Bağlantı | Neyi destekler | Durum / eksik künye |
|---|---|---|---|---|
| 1 | N. Provos and D. Mazières, "A Future-Adaptable Password Scheme," in *Proc. USENIX Annual Technical Conf.*, Monterey, CA, USA, Jun. 1999, pp. 81–92. | https://www.usenix.org/conference/1999-usenix-annual-technical-conference/future-adaptable-password-scheme | bcrypt'in tasarımı: ayarlanabilir maliyet; sabit maliyetli özetleme donanım hızlandıkça zayıflar. Parola saklama (BCrypt) bölümü, kripto gösterimi | bulundu |
| 2 | M. Weir, S. Aggarwal, B. de Medeiros, and B. Glodek, "Password cracking using probabilistic context-free grammars," in *Proc. 30th IEEE Symp. Security and Privacy*, Oakland, CA, USA, May 2009, pp. 391–405, doi: 10.1109/SP.2009.8. | https://doi.org/10.1109/SP.2009.8 | Gerçek sızmış parolalardan öğrenen saldırı, sözlük saldırısından daha çok parola kırar (özette: John the Ripper'a göre %28-%129 fazla). B-02 / parola politikası, kripto gösterimi | bulundu |
| 3 | A. Doupé, M. Cova, and G. Vigna, "Why Johnny can't pentest: An analysis of black-box web vulnerability scanners," in *Detection of Intrusions and Malware, and Vulnerability Assessment (DIMVA 2010)*, LNCS 6201, Springer, 2010, pp. 111–131, doi: 10.1007/978-3-642-14215-4_7. | https://doi.org/10.1007/978-3-642-14215-4_7 | 11 kara kutu tarayıcıyı test eder; karmaşık uygulamalarda tarayıcı kapsamının sınırlı olduğunu tartışır. ZAP taramasının sınırları (11 sn, 96 adres, yalnız Admin) | bulundu |
| 4 | K. Fu, E. Sit, K. Smith, and N. Feamster, "Dos and don'ts of client authentication on the Web," in *Proc. 10th USENIX Security Symp.*, Washington, DC, USA, Aug. 2001. | https://www.usenix.org/conference/10th-usenix-security-symposium/dos-and-donts-client-authentication-web | 27 sitenin istemci kimlik doğrulamasını inceler; zayıflıklar çoğunlukla çerezlerdeki doğrulayıcıların özensiz kullanımından gelir. Oturum / token yönetimi (B-04, B-05) | bulundu; **sayfa aralığı ve başlığın tam yazımı** doğrulanacak |
| 5 | W. G. J. Halfond, J. Viegas, and A. Orso, "A classification of SQL-injection attacks and countermeasures," in *Proc. Int. Symp. Secure Software Engineering (ISSSE)*, Mar. 2006. | https://sites.cc.gatech.edu/home/orso/papers/halfond.viegas.orso.ISSSE06.pdf | SQL enjeksiyonu sınıflandırması (enjeksiyon mekanizması / amaç) ve karşı önlemler. SQLi bölümü: saldırı nasıl çalışır, parametreli sorgu savunması | bulundu; **yer ISSSE 2006** (ISSTA değil; ilk hatırladığım yanlıştı), sayfa aralığı doğrulanacak |
| 6 | J. Bonneau, C. Herley, P. C. van Oorschot, and F. Stajano, "The quest to replace passwords: A framework for comparative evaluation of Web authentication schemes," in *Proc. IEEE Symp. Security and Privacy*, San Francisco, CA, USA, May 2012. | https://ieeexplore.ieee.org/abstract/document/6234436 | Parola dışı kimlik doğrulama şemalarının kullanılabilirlik / konuşlandırma / güvenlik karşılaştırması; parolaların neden sürdüğü. Giriş / arka plan (kimlik doğrulama) | bulundu; **sayfa aralığı ve DOI** IEEE sayfasından alınacak |
| 7 | L. Weichselbaum, M. Spagnuolo, S. Lekies, and A. Janc, "CSP is dead, long live CSP! On the insecurity of whitelists and the future of Content Security Policy," in *Proc. 23rd ACM Conf. Computer and Communications Security (CCS)*, Vienna, Austria, 2016. | https://research.google/pubs/pub45542/ | Özet: 26.011 CSP politikasında %94,72'sinde atlatma bulundu, alan adı beyaz listeleri sorunlu. B-06 sınırı (arayüzde CSP yok), öneriler bölümü (nonce / `strict-dynamic` tabanlı CSP) | bulundu; **sayfa aralığı / DOI** ACM sayfasından alınacak |
| 8 | D. Florêncio, C. Herley, and P. C. van Oorschot, "An administrator's guide to Internet password research," in *Proc. 28th Large Installation System Administration Conf. (LISA14)*, Seattle, WA, USA, Nov. 2014, pp. 44–61. | https://www.usenix.org/conference/lisa14/conference-program/presentation/florencio | Parola bileşim kuralları, parola süresi dolması, hesap kilidi gibi politikaların etkisini ele alır. B-02 (parola politikası), B-03 (kilit / hız sınırı tasarımı) | bulundu |

## Akademik olmayan, destekleyici (kaynakça sayısına KATMA; gerekirse "diğer kaynaklar")

| Künye | Bağlantı | Neyi destekler | Durum |
|---|---|---|---|
| IETF RFC 8725, *JSON Web Token Best Current Practices*, Feb. 2020 (yazarlar doğrulanacak) | https://datatracker.ietf.org/doc/html/rfc8725 | JWT'de algoritma doğrulaması (§3.1), `none` algoritması; JWT imza gösterimi (`probe10`) | bulundu |
| OWASP, "Unrestricted File Upload" | https://owasp.org/www-community/vulnerabilities/Unrestricted_File_Upload | B-07 dosya yükleme | bulundu |
| CWE-434, "Unrestricted Upload of File with Dangerous Type" | https://cwe.mitre.org/data/definitions/434 | B-07 | bulundu |
| OWASP ZAP projesi, v2.17.1 | https://github.com/zaproxy/zaproxy/releases/tag/v2.17.1 | kullanılan araç ve sürüm (kaynakçada araç olarak) | doğrulandı (indirmede özet değeri GitHub'ınkiyle eşleşti) |

## Bulundu ama atıf için henüz yetersiz (ek araştırma gerekir)

- JWT kütüphanelerinin büyük ölçekli güvenlik değerlendirmesi, **NDSS 2026** (43 kütüphane, 31 yeni sorun; arama özetinde yazar ve başlık yoktu: https://www.ndss-symposium.org/wp-content/uploads/2026-f697-paper.pdf). Başlık ve yazarlar açılıp doğrulanırsa JWT için en güçlü akademik kaynak olur.
- Dosya yükleme için akademik adaylar: FUSE, NDSS 2020 (https://www.ndss-symposium.org/wp-content/uploads/2020/02/23126.pdf); URadar, IEEE TIFS 2024; Oz ve ark., WWW 2024 (DOI 10.1145/3589334.3645342). Yazarlar / tam künye açılmadı.
- Risk değerlendirme yöntemi (olasılık × etki) için bir kaynak (ör. NIST SP 800-30 gibi bir standart ya da akademik bir risk analizi makalesi) henüz bakılmadı; RISK_TABLOSU'ndaki ölçek yazarın tanımıdır, bir kaynağa dayandırılmak istenirse seçilmeli.

## Geliştiricinin yapacağı

1. 8 bağlantıyı aç; makale gerçekten var mı, başlık / yazar / yıl künyeyle uyuşuyor mu, bakılsın (özellikle 4, 5, 6, 7'nin eksik künyeleri).
2. Hocanın istediği biçim (APA / IEEE) seçilsin; ben künyeleri o biçime çeviririm.
3. Konu uyumunu sen onaylayınca bu dosyanın "Durum" sütununu "doğrulandı" yapar, rapora işlerim.
