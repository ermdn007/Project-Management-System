<!--
RAPOR İSKELETİ (COEN423, Option 3). Görünen metin İngilizce (teslim dili); HTML yorum satırlarındaki notlar Türkçe ve PDF'e girmez.
Bölüm sırası hocanın PDF'indeki "Documentation Structure" ile aynı. Her bölümde: ne yazılacak + gerçek veri nerede.
KURAL: [TODO] işaretli yer boş, ölçülmemiş / bilinmeyen şey doldurulmuş gibi yazılmaz. Kaynak (reference) uydurulmaz:
kaynakları geliştirici doğrular, doğrulananlar docs/guvenlik/KAYNAKLAR.md'ye girer.
Rubrik ağırlığı: Problem 10 · Teknik derinlik 20 · Tehdit/risk 20 · Uygulama/gösterim 20 · Belge kalitesi 15 · Kaynak 5 · Sunum 10.
PDF üretimi: henüz seçilmedi (Markdown -> PDF aracı geliştiriciyle konuşulacak).
-->

# Web Application Security Analysis of a Task-Management System: Vulnerability Assessment, Hardening and Risk Reduction

## Cover page

- **Course code:** COEN423
- **Course title:** Security of Computer Systems & Networks
- **Project title:** [TODO: final title]
- **Student name / ID:** Erdem Duman / 22101830
- **Lecturer:** Ahmed Hussain
- **Submission date:** [TODO: teslimden bir hafta önce girilecek]
- **Selected option:** Option 3 – Web Application Security Analysis

## Table of contents

[TODO: PDF aracı seçilince otomatik üretilecek]

## 1. Introduction

### 1.1 Background
<!-- Ne yazılacak: sistem kısaca (görev/proje takibi, bir kurum için başlayıp ders projesine dönüştü); web uygulamalarında kimlik doğrulama / yetki / dosya yükleme riskleri. Kurum adı raporda geçmez (kurum adı koda gömülmez kuralı). -->

### 1.2 Importance of security
<!-- Ne yazılacak: sistem kişisel veri (kullanıcılar, aktivite günlüğü) ve iş verisi tutuyor; yetki hatası = başkasının verisi. Kaynak gerekiyorsa literatürden (KAYNAKLAR.md). -->

## 2. Problem statement

<!-- Ne yazılacak: "Bir web uygulaması geliştirme sırasında güvenlik gözden geçirmesi yapılmadan hangi zafiyetler birikir ve ölçülebilir şekilde nasıl azaltılır?" 1-2 paragraf. -->

## 3. Objectives

<!-- Hocanın hedefleriyle eşle: tehdit/zafiyet anlama, risk değerlendirmesi, kontrol uygulama, temel güvenlik testi, profesyonel belgeleme, kriptografi temelleri (parola saklama: BCrypt, JWT imzası). -->
1. Identify vulnerabilities in a working web application, in an isolated laboratory only.
2. Demonstrate the attacks safely and explain how each works.
3. Implement secure-coding fixes and measure the before/after difference.
4. Rate the risk before and after, and state what remains.

## 4. Literature review

<!-- EN AZ 5 AKADEMİK KAYNAK (APA veya IEEE). [TODO] Geliştirici kaynakları bulup doğrular; ben uydurmam.
     Önerilen konu başlıkları (kaynak aranacak): (a) web uygulaması zafiyet sınıfları ve sıklıkları, (b) oturum / token tabanlı kimlik doğrulama güvenliği (JWT), (c) parola saklama (adaptif hash), (d) dosya yükleme güvenliği, (e) risk değerlendirme yöntemleri (olasılık × etki), (f) otomatik güvenlik tarayıcılarının etkinliği. -->

[TODO: kaynaklar KAYNAKLAR.md'de aday olarak hazır (8 akademik, 4 destekleyici); geliştirici doğruladıktan sonra buraya IEEE / APA künyesiyle taşınır ve her biri metinde atıf alır]

## 5. Methodology

### 5.1 Tools used
<!-- Gerçekten kullanılanlar: OWASP ZAP 2.17.1 (aktif tarama), elle yazılmış Python probe betikleri (kanit/probe1..9), curl, tarayıcı (Chrome) ile arayüz denemesi, xUnit (backend 255 test), Vitest (14 test), npm audit, dotnet list package --vulnerable. KULLANILMAYANLAR (Nmap, Wireshark, Nessus, OpenVAS): yazma, "kullanılmadı" de. -->

### 5.2 Environment setup
<!-- Gerçek veri: izole lab (kanit/lab_kur.sh): boş SQLite veritabanı, localhost:5199, gerçek veritabanı kullanılmaz; etik: yalnız kendi uygulaması, yerelde, gerçek ağ taraması yok. -->

### 5.3 Approach
<!-- Gerçek veri: PLAN.md yol haritası: (1) kod okuma + yerel tarama + elle test -> bulgular, (2) risk tablosu, düzeltme, önce/sonra ölçümü, (3) rapor. Her bulgu: "doğrulandı / kod okuması / çürütüldü" etiketi (BULGULAR.md). -->

## 6. System description

<!-- Gerçek veri (CLAUDE.md): ASP.NET Core (net9.0) + EF Core + SQLite; JWT + BCrypt; React 19 + TypeScript + Vite. Modüller: Auth, Users, Tasks, CustomTable, RoutineWorkLog, TaskNotes, Tags, Reports, ActivityLog, Trash, Notifications. Roller: Admin, Tam Yetki, Çalışma Yetkisi, Ziyaretçi + göreve özel yetki. [TODO: mimari diyagram (istemci - API - veritabanı - dosya depolama), güven sınırları işaretli] -->

[TODO: architecture / trust-boundary diagram]

## 7. Threat analysis

<!-- Ne yazılacak: varlıklar (hesaplar, token, görev verisi, ekler), saldırgan modelleri (kimliksiz dış, kimlikli düşük yetkili, çalınmış token), saldırı yüzeyi (API uçları, dosya yükleme, Excel içe aktarma, tarayıcı depolaması). [TODO: STRIDE veya benzeri bir çerçeve seçilecekse kaynağı doğrulanmalı] -->

## 8. Vulnerability analysis

<!-- Kaynak: BULGULAR.md. Her bulgu için alt başlık: ne, nerede, saldırı nasıl çalışır, kanıt (kanit/ dosyası), ders konusuyla eşleşmesi. Sıra:
 8.1 B-01 Open registration, first user becomes Admin      (broken authentication)
 8.2 B-02 Unvalidated account input                       (weak password policy)
 8.3 B-03 No brute-force protection                       (broken authentication)
 8.4 B-04 Tokens cannot be revoked, role read from token  (insecure session management)
 8.5 B-05 Token accepted in URL query string              (insecure session management)
 8.6 B-06 Missing security headers                        (misconfiguration)
 8.7 B-07 No file-type validation on upload               (insecure file upload)
 8.8 B-08 Vulnerable dependencies (xlsx)                  (known vulnerable component)
 8.9 B-09 No password-change flow                         (weak password management)
 8.10 B-10 Visitor role could write notes                 (broken access control)
 8.11 B-11 Error response leaks internal class names      (information disclosure)
 8.12 B-12 Long file extension -> unhandled 500           (input validation)
 8.13 B-13 Concurrent update/delete -> 500 (ZAP)          (error handling)
 8.14 B-14 swagger.json without security header (ZAP)     (misconfiguration)
 8.15 Controls that held (SQL injection, stored XSS, IDOR / horizontal access, path traversal, weak password storage = BCrypt kod okuması)
 Dikkat: B-01 .. B-14 sırası kronolojik değil mantıksal; ders örneklerini (SQLi, XSS, broken auth, weak password storage, insecure session) mutlaka açıkça işaretle. "Zayıf parola saklama" için BCrypt'in doğru olduğunu söyle, kırma denemesi yapılmadığını da. -->

## 9. Risk assessment table

<!-- Kaynak: RISK_TABLOSU.md (ölçek tanımı, 14 satır önce/sonra, toplam 139 -> 51). Puanlar yazarın yargısıdır, ölçüm değil: raporda da böyle yaz. [TODO: geliştirici puanları gözden geçirdi mi?] -->

[TODO: tabloyu RISK_TABLOSU.md'den taşı; ölçek tanımı tablonun üstünde]

## 10. Implementation / demonstration

<!-- Kriptografi gösterimleri (hocanın hedefi): kanit/kripto_demo (SHA-256 tuzsuz vs BCrypt, tahmin başına maliyet, +1 iş faktörü ≈ 2×; küçük sözlükle iki biçimde de aynı 4/6 kırıldı = zayıf parola BCrypt ile korunmaz) ve probe10 (JWT imza sahteciliği reddi). Sonuçlar OLCUMLER.md'de, sınırlarıyla. Her bulgu için "önce" ve "sonra" kanıtı (kanit/probe*_once / _sonra çıktıları), güvenli kodlama çözümü (kod özeti, tam kod değil). Örnek akış: B-04 önce: rolü düşürülen kullanıcının eski token'ı görev oluşturdu (200); sonra 403 / 401. Ekran görüntüleri [TODO: kanit/ klasörüne alınacak; görev detay sayfasında ekran görüntüsü aracı takılıyor, notlara bak]. -->

### 10.1 Attack demonstrations (laboratory only)
### 10.2 Security implementation (secure-coding solutions)
### 10.3 Before and after comparison

## 11. Results

<!-- Kaynak: OLCUMLER.md. ZAP: 48.437 istek, 3 düşük/bilgi uyarısı; backend 255 test, Vitest 14; npm audit 0; B-04 gecikme ölçümü (+0,31 ms, gösterge olarak, gürültü içinde). Risk toplamı 139 -> 51 (~%63, yazarın puanı). -->

## 12. Security recommendations

<!-- Bu projenin yapmadıkları ve ileride yapılacaklar (DURUM.md "Canlıya hazırlık"): React arayüzü için CSP, ters vekil arkasında ForwardedHeaders, Postgres, KVKK aydınlatma metni hukuki onayı, token süresinin kısaltılması (7 gün), hesap bazlı kilit tasarımı, durum adı gibi metin alanlarında karakter kısıtı (savunma derinliği), düzenli npm audit / Dependabot. -->

## 13. Limitations

<!-- Dürüst sınırlar (OLCUMLER.md, BULGULAR.md "Sınır" notları): tek geliştirici, tek uygulama; ZAP yalnız Admin jetonuyla ve 96 örnek adresle; yük/DoS, gerçek bozuk Excel, derin ek içeriği / virüs taraması, HSTS gerçek HTTPS'te, BCrypt kırma denenmedi; hız sınırı IP bazlı (NAT, dağıtık saldırı); puanlar yargıdır. -->

## 14. Conclusion

## References

<!-- [TODO] APA veya IEEE; yalnız doğrulanmış kaynaklar. Araç sürümleri (ZAP 2.17.1 vb.) için resmi sayfa bağlantıları da eklenebilir. -->

## Appendix (project files to submit)

<!-- Hoca "Project Files: scripts, configuration, code, diagrams" istiyor. Gönderilecekler: docs/guvenlik/kanit/* (probe betikleri, lab_kur.sh, zap_plan.yaml, zap_calistir.sh, çıktılar), kaynak kod, diyagramlar. Gizli bilgi (Notes.txt, Project Fazs.txt, user-secrets) pakete GİRMEZ. -->
