// COEN423 / Option 3: "zayıf parola saklama" gösterimi. YALNIZ bu dosyadaki uydurma parolalarla çalışır;
// gerçek veritabanına ya da gerçek kullanıcıya dokunmaz. Çalıştırma: dotnet run (bu klasörden).
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using BCryptNet = BCrypt.Net.BCrypt;

Console.OutputEncoding = Encoding.UTF8;

string Sha256Hex(string s) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(s))).ToLowerInvariant();

// Sızmış bir "kullanıcı tablosu" (uydurma). İki kullanıcı aynı zayıf parolayı kullanıyor.
var users = new (string Name, string Password)[]
{
    ("alice", "password123"), ("bob", "password123"), ("carol", "Welcome2024"),
    ("dave", "Mavi.Deniz.1905"), ("erin", "k7#Qz9vL!m2Xr8Tp"), ("frank", "qwerty"),
};

// Saldırganın sözlüğü: sızmış parola listelerinde sık geçen, kısa bir örnek (elle yazıldı, indirilmedi).
var wordlist = new[]
{
    "123456", "password", "12345678", "qwerty", "123456789", "12345", "1234", "111111", "1234567", "dragon",
    "123123", "baseball", "abc123", "football", "monkey", "letmein", "shadow", "master", "666666", "qwertyuiop",
    "123321", "mustang", "1234567890", "michael", "654321", "superman", "1qaz2wsx", "password1", "password123", "Welcome2024",
};

Console.WriteLine("=== 1. Saklama biçimleri (aynı 6 kullanıcı) ===");
var sha = users.ToDictionary(u => u.Name, u => Sha256Hex(u.Password));
var bcrypt = users.ToDictionary(u => u.Name, u => BCryptNet.HashPassword(u.Password)); // projedeki çağrının aynısı (AuthService)
foreach (var u in users)
{
    Console.WriteLine($"{u.Name,-6} SHA-256: {sha[u.Name][..24]}…   BCrypt: {bcrypt[u.Name]}");
}
Console.WriteLine($"alice ve bob aynı parolayı kullanıyor -> SHA-256 özetleri aynı mı? {sha["alice"] == sha["bob"]}; BCrypt özetleri aynı mı? {bcrypt["alice"] == bcrypt["bob"]}");
var prefix = bcrypt["alice"][..7];
Console.WriteLine($"Projenin BCrypt önekinden okunan sürüm / maliyet: {prefix}  (iş faktörü = {prefix.Split('$')[2]}, yani 2^{prefix.Split('$')[2]} tur; kütüphane varsayılanı, projede açıkça ayarlanmadı)");

Console.WriteLine("\n=== 2. Sözlük saldırısı: tuzsuz SHA-256 ===");
var sw = Stopwatch.StartNew();
var lookup = wordlist.ToDictionary(Sha256Hex, w => w); // sözlüğü BİR kez özetle, tüm tabloya karşı kullan
var crackedSha = users.Where(u => lookup.ContainsKey(sha[u.Name])).Select(u => u.Name).ToList();
sw.Stop();
Console.WriteLine($"{wordlist.Length} özet hesaplandı, {sw.Elapsed.TotalMilliseconds:F2} ms; kırılan: {crackedSha.Count}/{users.Length} -> {string.Join(", ", crackedSha)}");

Console.WriteLine("\n=== 3. Aynı sözlük saldırısı: BCrypt (tuzlu, maliyetli) ===");
sw.Restart();
var verifies = 0;
var crackedBc = new List<string>();
foreach (var u in users)
{
    foreach (var w in wordlist)
    {
        verifies++;
        if (BCryptNet.Verify(w, bcrypt[u.Name])) { crackedBc.Add(u.Name); break; }
    }
}
sw.Stop();
Console.WriteLine($"{verifies} doğrulama (her kullanıcı için ayrı, tuz yüzünden önceden hesaplanamaz), {sw.Elapsed.TotalSeconds:F1} sn; kırılan: {crackedBc.Count}/{users.Length} -> {string.Join(", ", crackedBc)}");
Console.WriteLine("Not: sözlükte olmayan 'dave' ve 'erin' iki biçimde de bu sözlükle kırılmadı; fark, tahmin başına maliyet ve tuzdur (bölüm 4).");

Console.WriteLine("\n=== 4. Tahmin başına maliyet (bu makinede ölçüldü, tek çekirdek) ===");
const int shaN = 2_000_000;
sw.Restart();
for (var i = 0; i < shaN; i++) { SHA256.HashData(BitConverter.GetBytes(i)); }
sw.Stop();
var shaRate = shaN / sw.Elapsed.TotalSeconds;
var target = bcrypt["erin"];
const int bcN = 12;
sw.Restart();
for (var i = 0; i < bcN; i++) { BCryptNet.Verify("yanlis" + i, target); }
sw.Stop();
var bcRate = bcN / sw.Elapsed.TotalSeconds;
Console.WriteLine($"SHA-256: {shaRate:N0} tahmin/sn   BCrypt (iş faktörü {prefix.Split('$')[2]}): {bcRate:F1} tahmin/sn   oran: yaklaşık {shaRate / bcRate:N0} kat");
const double space = 1e9; // örnek arama uzayı: 1 milyar tahmin
Console.WriteLine($"1 milyar tahmin (tek çekirdek, ekstrapolasyon): SHA-256 ~ {space / shaRate:N0} sn; BCrypt ~ {space / bcRate / 86400 / 365:N1} yıl");
Console.WriteLine("Ölçülmeyen: GPU / özel donanım hızları, çok çekirdekli saldırı. Bu sayılar yalnızca bu makinedeki tek çekirdek ölçümüdür.");

Console.WriteLine("\n=== 5. İş faktörü maliyeti (tek hash süresi) ===");
foreach (var cost in new[] { 10, 11, 12, 13 })
{
    sw.Restart();
    BCryptNet.HashPassword("ornek", cost);
    sw.Stop();
    Console.WriteLine($"iş faktörü {cost}: {sw.Elapsed.TotalMilliseconds:F0} ms");
}
Console.WriteLine("Her +1 maliyeti yaklaşık ikiye katlar; saldırgan için de, giriş yapan kullanıcı için de.");
